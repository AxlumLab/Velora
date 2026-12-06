// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: class for input scope definition
//
// Please refer to the design specfication http://avalon/Cicero/Specifications/Stylable%20InputScope.mht

using System.Collections;
using MS.Internal.PresentationCore;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

[TypeConverter("System.Windows.Input.InputScopeConverter, PresentationCore, Version=" + BuildInfo.WCP_VERSION +
               ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN + ", Custom=null")]
public class InputScope
{
    private readonly IList<InputScopePhrase> _phraseList = new List<InputScopePhrase>();


    private readonly IList<InputScopeName> _scopeNames = new List<InputScopeName>();
    private string _regexString;
    private string _srgsMarkup;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public IList Names => (IList)_scopeNames;

    [DefaultValue(null)]
    public string SrgsMarkup
    {
        get => _srgsMarkup;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _srgsMarkup = value;
        }
    }

    [DefaultValue(null)]
    public string RegularExpression
    {
        get => _regexString;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _regexString = value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public IList PhraseList => (IList)_phraseList;
}

[ContentProperty("NameValue")]
[TypeConverter("System.Windows.Input.InputScopeNameConverter, PresentationCore, Version=" + BuildInfo.WCP_VERSION +
               ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN + ", Custom=null")]
public class InputScopeName : IAddChild
{
    private InputScopeNameValue _nameValue;
    // NOTE: this is a class rather than a simple string so that we can add more hint information
    //           for input phrase such as typing stroke, pronouciation etc.
    //           should be enhanced as needed.


    public InputScopeName()
    {
    }

    public InputScopeName(InputScopeNameValue nameValue)
    {
        _nameValue = nameValue;
    }


    public InputScopeNameValue NameValue
    {
        get => _nameValue;
        set
        {
            if (!IsValidInputScopeNameValue(value))
                throw new ArgumentException(SR.Format(SR.InputScope_InvalidInputScopeName, "value"));
            _nameValue = value;
        }
    }


    public void AddChild(object value)
    {
        throw new NotImplementedException();
    }

    public void AddText(string name)
    {
        // throw new System.NotImplementedException();
    }


    private bool IsValidInputScopeNameValue(InputScopeNameValue name)
    {
        switch (name)
        {
            case InputScopeNameValue.Default: break; // = 0,  // IS_DEFAULT
            case InputScopeNameValue.Url: break; // = 1,  // IS_URL
            case InputScopeNameValue.FullFilePath: break; // = 2,  // IS_FILE_FULLFILEPATH
            case InputScopeNameValue.FileName: break; // = 3,  // IS_FILE_FILENAME
            case InputScopeNameValue.EmailUserName: break; // = 4,  // IS_EMAIL_USERNAME
            case InputScopeNameValue.EmailSmtpAddress: break; // = 5,  // IS_EMAIL_SMTPEMAILADDRESS
            case InputScopeNameValue.LogOnName: break; // = 6,  // IS_LOGINNAME
            case InputScopeNameValue.PersonalFullName: break; // = 7,  // IS_PERSONALNAME_FULLNAME
            case InputScopeNameValue.PersonalNamePrefix: break; // = 8,  // IS_PERSONALNAME_PREFIX
            case InputScopeNameValue.PersonalGivenName: break; // = 9,  // IS_PERSONALNAME_GIVENNAME
            case InputScopeNameValue.PersonalMiddleName: break; // = 10, // IS_PERSONALNAME_MIDDLENAME
            case InputScopeNameValue.PersonalSurname: break; // = 11, // IS_PERSONALNAME_SURNAME
            case InputScopeNameValue.PersonalNameSuffix: break; // = 12, // IS_PERSONALNAME_SUFFIX
            case InputScopeNameValue.PostalAddress: break; // = 13, // IS_ADDRESS_FULLPOSTALADDRESS
            case InputScopeNameValue.PostalCode: break; // = 14, // IS_ADDRESS_POSTALCODE
            case InputScopeNameValue.AddressStreet: break; // = 15, // IS_ADDRESS_STREET
            case InputScopeNameValue.AddressStateOrProvince: break; // = 16, // IS_ADDRESS_STATEORPROVINCE
            case InputScopeNameValue.AddressCity: break; // = 17, // IS_ADDRESS_CITY
            case InputScopeNameValue.AddressCountryName: break; // = 18, // IS_ADDRESS_COUNTRYNAME
            case InputScopeNameValue.AddressCountryShortName: break; // = 19, // IS_ADDRESS_COUNTRYSHORTNAME
            case InputScopeNameValue.CurrencyAmountAndSymbol: break; // = 20, // IS_CURRENCY_AMOUNTANDSYMBOL
            case InputScopeNameValue.CurrencyAmount: break; // = 21, // IS_CURRENCY_AMOUNT
            case InputScopeNameValue.Date: break; // = 22, // IS_DATE_FULLDATE
            case InputScopeNameValue.DateMonth: break; // = 23, // IS_DATE_MONTH
            case InputScopeNameValue.DateDay: break; // = 24, // IS_DATE_DAY
            case InputScopeNameValue.DateYear: break; // = 25, // IS_DATE_YEAR
            case InputScopeNameValue.DateMonthName: break; // = 26, // IS_DATE_MONTHNAME
            case InputScopeNameValue.DateDayName: break; // = 27, // IS_DATE_DAYNAME
            case InputScopeNameValue.Digits: break; // = 28, // IS_DIGITS
            case InputScopeNameValue.Number: break; // = 29, // IS_NUMBER
            case InputScopeNameValue.OneChar: break; // = 30, // IS_ONECHAR
            case InputScopeNameValue.Password: break; // = 31, // IS_PASSWORD
            case InputScopeNameValue.TelephoneNumber: break; // = 32, // IS_TELEPHONE_FULLTELEPHONENUMBER
            case InputScopeNameValue.TelephoneCountryCode: break; // = 33, // IS_TELEPHONE_COUNTRYCODE
            case InputScopeNameValue.TelephoneAreaCode: break; // = 34, // IS_TELEPHONE_AREACODE
            case InputScopeNameValue.TelephoneLocalNumber: break; // = 35, // IS_TELEPHONE_LOCALNUMBER
            case InputScopeNameValue.Time: break; // = 36, // IS_TIME_FULLTIME
            case InputScopeNameValue.TimeHour: break; // = 37, // IS_TIME_HOUR
            case InputScopeNameValue.TimeMinorSec: break; // = 38, // IS_TIME_MINORSEC
            case InputScopeNameValue.NumberFullWidth: break; // = 39, // IS_NUMBER_FULLWIDTH
            case InputScopeNameValue.AlphanumericHalfWidth: break; // = 40, // IS_ALPHANUMERIC_HALFWIDTH
            case InputScopeNameValue.AlphanumericFullWidth: break; // = 41, // IS_ALPHANUMERIC_FULLWIDTH
            case InputScopeNameValue.CurrencyChinese: break; // = 42, // IS_CURRENCY_CHINESE
            case InputScopeNameValue.Bopomofo: break; // = 43, // IS_BOPOMOFO
            case InputScopeNameValue.Hiragana: break; // = 44, // IS_HIRAGANA
            case InputScopeNameValue.KatakanaHalfWidth: break; // = 45, // IS_KATAKANA_HALFWIDTH
            case InputScopeNameValue.KatakanaFullWidth: break; // = 46, // IS_KATAKANA_FULLWIDTH
            case InputScopeNameValue.Hanja: break; // = 47, // IS_HANJA
            case InputScopeNameValue.PhraseList: break; // = -1, // IS_PHRASELIST
            case InputScopeNameValue.RegularExpression: break; // = -2, // IS_REGULAREXPRESSION
            case InputScopeNameValue.Srgs: break; // = -3, // IS_SRGS
            case InputScopeNameValue.Xml: break; // = -4, // IS_XML
            default:
                return false;
        }

        return true;
    }
}

[ContentProperty("Name")]
public class InputScopePhrase : IAddChild
{
    // NOTE: this is a class rather than a simple string so that we can add more hint information
    //           for input phrase such as typing stroke, pronouciation etc.
    //           should be enhanced as needed.


    public InputScopePhrase()
    {
    }

    public InputScopePhrase(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }


    public string Name { get; set; }

    public void AddChild(object value)
    {
        throw new NotImplementedException();
    }

    public void AddText(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }
}