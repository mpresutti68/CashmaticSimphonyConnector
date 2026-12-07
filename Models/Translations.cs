// Decompiled with JetBrains decompiler
// Type: CashmaticSimphonyConnector.Models.Translations
// Assembly: CashmaticSimphonyConnector, Version=1.0.0.10, Culture=neutral, PublicKeyToken=null
// MVID: 1B2BEFA3-0A5C-40E6-8C89-B2C04B72419E
// Assembly location: C:\Progetti\CashMatic\CashmaticSimphonyConnector.dll

using System;
using System.Collections.Generic;

#nullable disable
namespace CashmaticSimphonyConnector.Models;

internal class Translations
{
  public string LblRequested { get; set; }

  public string LblInserted { get; set; }

  public string LblDispensed { get; set; }

  public string LblNotDispensed { get; set; }

  public string LblCancel { get; set; }

  public string LblOk { get; set; }

  public void Parse(string translations)
  {
    if (string.IsNullOrWhiteSpace(translations))
      return;

    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    string[] lines = translations.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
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
      if (!map.ContainsKey(key))
        map[key] = value;
    }

    this.LblRequested = map.TryGetValue("lbl_requested", out string req) ? req : string.Empty;
    this.LblInserted = map.TryGetValue("lbl_inserted", out string ins) ? ins : string.Empty;
    this.LblDispensed = map.TryGetValue("lbl_dispensed", out string disp) ? disp : string.Empty;
    this.LblNotDispensed = map.TryGetValue("lbl_not_dispensed", out string notDisp) ? notDisp : string.Empty;
    this.LblCancel = map.TryGetValue("lbl_cancel", out string cancel) ? cancel : string.Empty;
    this.LblOk = map.TryGetValue("lbl_ok", out string ok) ? ok : string.Empty;
  }

  public void Initialize(string lang)
  {
    switch (lang)
    {
      case "it":
        this.LblRequested = string.IsNullOrEmpty(this.LblRequested) ? "Richiesto:" : this.LblRequested;
        this.LblInserted = string.IsNullOrEmpty(this.LblInserted) ? "Inserito:" : this.LblInserted;
        this.LblDispensed = string.IsNullOrEmpty(this.LblDispensed) ? "Erogato:" : this.LblDispensed;
        this.LblNotDispensed = string.IsNullOrEmpty(this.LblNotDispensed) ? "Non erogato:" : this.LblNotDispensed;
        this.LblCancel = string.IsNullOrEmpty(this.LblCancel) ? "Annulla" : this.LblCancel;
        this.LblOk = string.IsNullOrEmpty(this.LblOk) ? "OK" : this.LblOk;
        break;
      case "es":
        this.LblRequested = string.IsNullOrEmpty(this.LblRequested) ? "Solicitado:" : this.LblRequested;
        this.LblInserted = string.IsNullOrEmpty(this.LblInserted) ? "Insertado:" : this.LblInserted;
        this.LblDispensed = string.IsNullOrEmpty(this.LblDispensed) ? "Dispensado:" : this.LblDispensed;
        this.LblNotDispensed = string.IsNullOrEmpty(this.LblNotDispensed) ? "No dispensado:" : this.LblNotDispensed;
        this.LblCancel = string.IsNullOrEmpty(this.LblCancel) ? "Cancelar" : this.LblCancel;
        this.LblOk = string.IsNullOrEmpty(this.LblOk) ? "OK" : this.LblOk;
        break;
      default:
        this.LblRequested = string.IsNullOrEmpty(this.LblRequested) ? "Requested:" : this.LblRequested;
        this.LblInserted = string.IsNullOrEmpty(this.LblInserted) ? "Inserted:" : this.LblInserted;
        this.LblDispensed = string.IsNullOrEmpty(this.LblDispensed) ? "Dispensed:" : this.LblDispensed;
        this.LblNotDispensed = string.IsNullOrEmpty(this.LblNotDispensed) ? "Not dispensed:" : this.LblNotDispensed;
        this.LblCancel = string.IsNullOrEmpty(this.LblCancel) ? "Cancel" : this.LblCancel;
        this.LblOk = string.IsNullOrEmpty(this.LblOk) ? "OK" : this.LblOk;
        break;
    }
  }
}
