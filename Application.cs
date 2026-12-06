// Decompiled with JetBrains decompiler
// Type: CashmaticSimphonyConnector.Application
// Assembly: CashmaticSimphonyConnector, Version=1.0.0.10, Culture=neutral, PublicKeyToken=null
// MVID: 1B2BEFA3-0A5C-40E6-8C89-B2C04B72419E
// Assembly location: C:\Progetti\CashMatic\CashmaticSimphonyConnector.dll

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using CashmaticSimphonyConnector.DialogsContext;
using CashmaticSimphonyConnector.Models;
using CashmaticSimphonyConnector.Source;
using Micros.Ops;
using Micros.Ops.Extensibility;
using Micros.PosCore.Extensibility;
using Micros.PosCore.Extensibility.UserInterface;
using static System.Collections.Specialized.BitVector32;

#nullable disable
namespace CashmaticSimphonyConnector;

public class Application : OpsExtensibilityApplication
{
  private readonly Settings settings = new Settings();
  private CashmaticApi api;
  private readonly Translations translations = new Translations();

  public Application(IExecutionContext context)
    : base(context)
  {
    this.Logger.LogAlways("DLL init");
    this.settings.Parse(this.DataStore.ReadExtensionApplicationContentTextByNameKey(this.OpsContext.RvcID, this.ApplicationName, "Settings"));
        //New Rtt vers
    ReadDataExtension();
        //end
    this.api = new CashmaticApi(this.settings.IpAddress, this.settings.Username, this.settings.Password, this.Logger);
    this.translations.Parse(this.DataStore.ReadExtensionApplicationContentTextByNameKey(this.OpsContext.RvcID, this.ApplicationName, "Translations"));
    this.translations.Initialize(this.GetCurrentLanguage());
  }
    //New Rtt vers
    private void ReadDataExtension()
    {
        int wksid = OpsContext.WorkstationID;
        const string table = "Workstation";

        // Verifica che il nome corrisponda esattamente a quello configurato in EMC
        const string colIp = "CashMatic_ipaddress";
        const string colUser = "CashMatic_user";
        const string colPwd = "CashMatic_pwd";
        const string colPayment = "CashMatic_payment_number";
        const string colCultureInfo = "CashMatic_culture_requested_amount";

        string[] campi = DataStore.ReadExtensionDataValues(table);
        if (campi == null || campi.Length == 0)
        {
            return;
        }

        bool HasColumn(string columnName) =>
            campi.Contains(columnName, StringComparer.OrdinalIgnoreCase);

        string TryRead(string columnName) =>
            HasColumn(columnName)
                ? DataStore.ReadExtensionDataValue(table, columnName, wksid)
                : null;

        string ip = TryRead(colIp);
        if (!string.IsNullOrWhiteSpace(ip))
        {
            settings.IpAddress = ip.Trim();
        }

        string user = TryRead(colUser);
        if (!string.IsNullOrWhiteSpace(user))
        {
            settings.Username = user;
        }

        string pwd = TryRead(colPwd);
        if (!string.IsNullOrWhiteSpace(pwd))
        {
            settings.Password = pwd;
        }

        string paymentRaw = TryRead(colPayment);
        if (!string.IsNullOrWhiteSpace(paymentRaw) && int.TryParse(paymentRaw.Trim(), out int paymentNumber))
        {
            settings.PaymentNumber = paymentNumber;
        }

        string cultureInfo = TryRead(colCultureInfo);
        if (!string.IsNullOrWhiteSpace(cultureInfo))
        {
            settings.CultureRequestedAmount = cultureInfo.Trim();
        }
    }

    private int CheckPaymentNumber(object paymethod)
    {
        if (paymethod != null && int.TryParse(paymethod.ToString(), out int paymentnumber))
        {
             return paymentnumber;
        }
        else
        {
            this.Logger.Log((ELogLevel)(-1), "Payment number parsing failed, keeping current value");
            return this.settings.PaymentNumber;
        }
    }
    [ExtensibilityMethod]
    public void DoPaymentExtensionMethod()
    {
        DoPaymentExtensionMethod(null);
    }
        
    [ExtensibilityMethod]
    public void DoPaymentExtensionMethod(object paymethod)
    {
        try
        {
            int paymentNumber = CheckPaymentNumber(paymethod);
            this.Logger.LogAlways($"DoPaymentExtensionMethod with culture {this.OpsContext.CurrentCultureInfo} with total due {this.OpsContext.CheckTotalDue}");
            double result;
            if (!double.TryParse(this.OpsContext.CheckTotalDue, NumberStyles.Any, (IFormatProvider) new CultureInfo(string.IsNullOrEmpty(this.settings.CultureRequestedAmount) ? this.OpsContext.CurrentCultureInfo : this.settings.CultureRequestedAmount), out result))
                this.Logger.Log((ELogLevel) (-1), "Parsing amount failed");
            else if (result <= 0.0)
            {
                this.Logger.Log((ELogLevel) (-1), "No amount provided " + this.OpsContext.CheckTotalDue);
            }
            else
            {
                int amount = (int) (result * 100.0);
                if (this.settings.RoundingPoint > 0)
                {
                    int num = amount;
                    amount = (int) (Math.Round((double) amount / (double) this.settings.RoundingPoint) * (double) this.settings.RoundingPoint);
                    if (num != amount)
                        this.Logger.Log((ELogLevel) (-1), $"Payment amount rounded from {num} to {amount}");
                }
                if (!this.settings.Test)
                {
                    this.Logger.Log((ELogLevel)(-1), $"Starting payment for {amount}");
                    try
                    { 
                        this.api.StartPayment(amount);
                    }
                    catch (Exception ex)
                    {
                        this.Logger.Log((ELogLevel)(-3), ex.Message);
                        this.OpsContext.ShowError(ex.Message);
                        return;
                    }
                    PaymentDialogContext paymentDialogContext = new PaymentDialogContext(ref this.api, this.Logger, this.translations);
                    ExtensibilityInPlaceHtmlDialogParameters dialogParameters = new ExtensibilityInPlaceHtmlDialogParameters();
                    dialogParameters.HTML = this.GetHtmlDialogFromResource("PaymentDialog");
                    ((ExtensibilityHtmlDialogParameters)dialogParameters).Context = (object)paymentDialogContext;
                    this.OpsContext.ShowExtensibilityHtmlDialog((ExtensibilityHtmlDialogParameters)dialogParameters);
                    if (paymentDialogContext.TransactionDetails == null)
                    {
                        this.OpsContext.ShowError("Transaction window closed forcefully");
                        return;
                    }
                    if (!(paymentDialogContext.TransactionDetails.End == "normal"))
                        return;
                }
                if (paymentNumber !=0)
                {
                    //CloseCheck((double)paymentDialogContext.TransactionDetails.Inserted / 100.0);
                    CloseCheck((double)amount / 100.0, paymentNumber);
                }
            }
        }
        catch (Exception ex)
        {
            this.Logger.Log((ELogLevel) (-3), $"Unhandled exception {ex.Message} - {ex}");
            throw;
         }
    }

  

    private void CloseCheck(double importo, int paymentNumber)
    {
        CultureInfo provider = string.IsNullOrEmpty(this.settings.CultureInsertedAmount) ? CultureInfo.CurrentCulture : new CultureInfo(this.settings.CultureInsertedAmount);
        //string str = ((double)paymentDialogContext.TransactionDetails.Inserted / 100.0).ToString("F2", (IFormatProvider)provider) ?? "";
        string str = ((importo).ToString("F2", (IFormatProvider)provider)) ?? "";
        this.Logger.Log((ELogLevel)(-1), "Closed payment with " + str);
        new OpsChangeDueRequest().AmountTendered = str;
        this.OpsContext.ProcessCommand(new OpsCommand()
        {
            Command = (OpsCommandType)2008,
            Number = (long)paymentNumber,
            Arguments = "Cash:Cash $ " + str
        });
    }

  private string GetCurrentLanguage()
  {
    try
    {
      object container = this.OpsContext.Container;
      if (container != null)
      {
        string fullName = container.GetType().FullName;
      }
      string str = container?.GetType().GetProperty("Language")?.GetValue(container)?.ToString();
      this.Logger.LogAlways("Language: " + str);
      return str.Split('-')[0].ToString() ?? "en";
    }
    catch
    {
      return "en";
    }
  }

  private string GetHtmlDialogFromResource(string dialogName)
  {
    string name = $"CashmaticSimphonyConnector.Dialogs.{dialogName}.html";
    using (Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
    {
      using (StreamReader streamReader = new StreamReader(manifestResourceStream))
        return streamReader.ReadToEnd();
    }
  }
}
