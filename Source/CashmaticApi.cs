// Decompiled with JetBrains decompiler
// Type: CashmaticSimphonyConnector.Source.CashmaticApi
// Assembly: CashmaticSimphonyConnector, Version=1.0.0.10, Culture=neutral, PublicKeyToken=null
// MVID: 1B2BEFA3-0A5C-40E6-8C89-B2C04B72419E
// Assembly location: C:\Progetti\CashMatic\CashmaticSimphonyConnector.dll

using CashmaticSimphonyConnector.Exceptions;
using CashmaticSimphonyConnector.Models;
using Micros.PosCore.Extensibility;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

#nullable disable
namespace CashmaticSimphonyConnector.Source;

internal class CashmaticApi : IDisposable
{
  private readonly ExtensibilityAppLogger Logger;
  private readonly HttpClient httpClient;
  private readonly Timer renewTimer;
  private bool disposed;

  public string IpAddress { get; set; }

  public string Username { get; set; }

  public string Password { get; set; }

  public CashmaticApi(
    string ipAddress,
    string username,
    string password,
    ExtensibilityAppLogger logger)
  {
    this.IpAddress = ipAddress;
    this.Username = username;
    this.Password = password;
    this.Logger = logger;

    var handler = new HttpClientHandler
    {
      // Cashmatic devices on local POS networks typically use self-signed certificates
      ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
    };
    this.httpClient = new HttpClient(handler)
    {
      Timeout = TimeSpan.FromSeconds(5.0)
    };
    this.renewTimer = new Timer(this.TimerRenewTokenCallback, null, 0, 60000);
  }

  private string TokenAccess { get; set; }

  private string TokenRenew { get; set; }

  private void TimerRenewTokenCallback(object state)
  {
    if (this.disposed)
      return;

    try
    {
      this.RenewToken();
    }
    catch (Exception ex)
    {
      this.Logger.Log((ELogLevel)(-3), $"Cashmatic API: Renew token failed {ex}");
    }
  }

  private async Task<JObject> ExecuteHttpCommand(string cmd, JObject data = null, bool canRetry = true)
  {
    string requestUri = $"https://{this.IpAddress}:50301/api/{cmd}";
    JObject payload = data ?? new JObject();
    string json = payload.ToString(Formatting.None);

    HttpResponseMessage httpResponseMessage;
    try
    {
      using (var request = new HttpRequestMessage(HttpMethod.Post, requestUri))
      {
        if (!string.IsNullOrEmpty(this.TokenAccess))
          request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", this.TokenAccess);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        httpResponseMessage = await this.httpClient.SendAsync(request).ConfigureAwait(false);
      }
    }
    catch (HttpRequestException ex)
    {
      if (ex.InnerException is WebException innerException && innerException.Status == WebExceptionStatus.ConnectFailure)
        throw new DeviceNotConnectedException();
      throw;
    }
    catch (TaskCanceledException)
    {
      throw new DeviceTimeoutException();
    }

    using (httpResponseMessage)
    {
      if ((httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized || httpResponseMessage.StatusCode == HttpStatusCode.Forbidden) && canRetry)
      {
        await this.Login().ConfigureAwait(false);
        return await this.ExecuteHttpCommand(cmd, data, false).ConfigureAwait(false);
      }

      if (httpResponseMessage.StatusCode != HttpStatusCode.OK)
        throw new CashmaticApiException((int)(1000 + httpResponseMessage.StatusCode), httpResponseMessage.ReasonPhrase);

      string body = await httpResponseMessage.Content.ReadAsStringAsync().ConfigureAwait(false);
      JObject jobject = JObject.Parse(body);
      int code = jobject["code"]?.ToObject<int>() ?? -1;
      if (code != 0)
        throw new CashmaticApiException(code, jobject["message"]?.ToObject<string>() ?? string.Empty);

      return jobject.ContainsKey(nameof(data)) ? jobject[nameof(data)].ToObject<JObject>() : new JObject();
    }
  }

  private async Task Login()
  {
    JObject data = new JObject
    {
      { "username", this.Username },
      { "password", this.Password },
      { "token", this.TokenRenew }
    };
    JObject response = await this.ExecuteHttpCommand("user/Login", data, false).ConfigureAwait(false);
    this.TokenAccess = response["token"]?.ToObject<string>();
  }

  private JObject ExecuteHttpCommandSync(string cmd, JObject data = null, bool canRetry = true)
  {
    return Task.Run(() => this.ExecuteHttpCommand(cmd, data, canRetry)).GetAwaiter().GetResult();
  }

  private void RenewToken()
  {
    this.TokenAccess = this.ExecuteHttpCommandSync("user/RenewToken")["token"]?.ToObject<string>();
  }

  public void StartPayment(int amount)
  {
    JObject data = new JObject
    {
      { nameof(amount), amount }
    };
    this.ExecuteHttpCommandSync("transaction/StartPayment", data);
  }

  public void CancelPayment() => this.ExecuteHttpCommandSync("transaction/CancelPayment");

  public Transaction ActiveTransaction()
  {
    return this.ExecuteHttpCommandSync("device/ActiveTransaction").ToObject<Transaction>();
  }

  public Transaction LastTransaction()
  {
    return this.ExecuteHttpCommandSync("device/LastTransaction").ToObject<Transaction>();
  }

  public void Dispose()
  {
    if (this.disposed)
      return;
    this.disposed = true;
    this.renewTimer?.Dispose();
    this.httpClient?.Dispose();
  }
}
