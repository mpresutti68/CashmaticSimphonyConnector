// Decompiled with JetBrains decompiler
// Type: CashmaticSimphonyConnector.Models.Settings
// Assembly: CashmaticSimphonyConnector, Version=1.0.0.10, Culture=neutral, PublicKeyToken=null
// MVID: 1B2BEFA3-0A5C-40E6-8C89-B2C04B72419E
// Assembly location: C:\Progetti\CashMatic\CashmaticSimphonyConnector.dll

using System;
using System.Collections.Generic;

#nullable disable
namespace CashmaticSimphonyConnector.Models;

internal class Settings
{
  public string Username { get; set; } = string.Empty;

  public string Password { get; set; } = string.Empty;

  public string IpAddress { get; set; } = string.Empty;

  public bool Test { get; set; } = false;

  public int PaymentNumber { get; set; } = 101;

  public int RoundingPoint { get; set; }

  public string CultureRequestedAmount { get; set; } = string.Empty;

  public string CultureInsertedAmount { get; set; } = string.Empty;

  public void Parse(string settings)
  {
    if (string.IsNullOrWhiteSpace(settings))
      return;

    var map = ParseKeyValues(settings);

    if (map.TryGetValue("username", out string username))
      this.Username = username;
    if (map.TryGetValue("password", out string password))
      this.Password = password;
    if (map.TryGetValue("ip_address", out string ipAddress))
      this.IpAddress = ipAddress.Trim();
    if (map.TryGetValue("payment_number", out string paymentRaw) && int.TryParse(paymentRaw.Trim(), out int paymentNumber))
      this.PaymentNumber = paymentNumber;
    if (map.TryGetValue("rounding_point", out string roundingRaw) && int.TryParse(roundingRaw.Trim(), out int roundingPoint))
      this.RoundingPoint = roundingPoint;
    if (map.TryGetValue("culture_requested_amount", out string cultureReq))
      this.CultureRequestedAmount = cultureReq.Trim();
    if (map.TryGetValue("culture_inserted_amount", out string cultureIns))
      this.CultureInsertedAmount = cultureIns.Trim();
    if (map.TryGetValue("test", out string testRaw))
      this.Test = testRaw.Trim() == "1";
  }

  private static Dictionary<string, string> ParseKeyValues(string content)
  {
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    string[] lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
    foreach (string rawLine in lines)
    {
      string line = rawLine.Trim();
      if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
        continue;

      int sepIndex = line.IndexOf('=');
      if (sepIndex <= 0)
        continue;

      string key = line.Substring(0, sepIndex).Trim();
      string value = line.Substring(sepIndex + 1);
      if (!result.ContainsKey(key))
        result[key] = value;
    }
    return result;
  }
}
