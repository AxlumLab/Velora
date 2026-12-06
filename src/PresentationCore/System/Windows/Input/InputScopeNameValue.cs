// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: InputScopeName enumeration
//
//

namespace System.Windows.Input;

public enum InputScopeNameValue
{
    // common input scopes
    Default = 0, // IS_DEFAULT
    Url = 1, // IS_URL
    FullFilePath = 2, // IS_FILE_FULLFILEPATH
    FileName = 3, // IS_FILE_FILENAME
    EmailUserName = 4, // IS_EMAIL_USERNAME
    EmailSmtpAddress = 5, // IS_EMAIL_SMTPEMAILADDRESS
    LogOnName = 6, // IS_LOGINNAME
    PersonalFullName = 7, // IS_PERSONALNAME_FULLNAME
    PersonalNamePrefix = 8, // IS_PERSONALNAME_PREFIX
    PersonalGivenName = 9, // IS_PERSONALNAME_GIVENNAME
    PersonalMiddleName = 10, // IS_PERSONALNAME_MIDDLENAME
    PersonalSurname = 11, // IS_PERSONALNAME_SURNAME
    PersonalNameSuffix = 12, // IS_PERSONALNAME_SUFFIX
    PostalAddress = 13, // IS_ADDRESS_FULLPOSTALADDRESS
    PostalCode = 14, // IS_ADDRESS_POSTALCODE
    AddressStreet = 15, // IS_ADDRESS_STREET
    AddressStateOrProvince = 16, // IS_ADDRESS_STATEORPROVINCE
    AddressCity = 17, // IS_ADDRESS_CITY
    AddressCountryName = 18, // IS_ADDRESS_COUNTRYNAME
    AddressCountryShortName = 19, // IS_ADDRESS_COUNTRYSHORTNAME
    CurrencyAmountAndSymbol = 20, // IS_CURRENCY_AMOUNTANDSYMBOL
    CurrencyAmount = 21, // IS_CURRENCY_AMOUNT
    Date = 22, // IS_DATE_FULLDATE
    DateMonth = 23, // IS_DATE_MONTH
    DateDay = 24, // IS_DATE_DAY
    DateYear = 25, // IS_DATE_YEAR
    DateMonthName = 26, // IS_DATE_MONTHNAME
    DateDayName = 27, // IS_DATE_DAYNAME
    Digits = 28, // IS_DIGITS
    Number = 29, // IS_NUMBER
    OneChar = 30, // IS_ONECHAR
    Password = 31, // is_password
    TelephoneNumber = 32, // IS_TELEPHONE_FULLTELEPHONENUMBER
    TelephoneCountryCode = 33, // IS_TELEPHONE_COUNTRYCODE
    TelephoneAreaCode = 34, // IS_TELEPHONE_AREACODE
    TelephoneLocalNumber = 35, // IS_TELEPHONE_LOCALNUMBER
    Time = 36, // IS_TIME_FULLTIME
    TimeHour = 37, // IS_TIME_HOUR
    TimeMinorSec = 38, // IS_TIME_MINORSEC
    NumberFullWidth = 39, // IS_NUMBER_FULLWIDTH
    AlphanumericHalfWidth = 40, // IS_ALPHANUMERIC_HALFWIDTH
    AlphanumericFullWidth = 41, // IS_ALPHANUMERIC_FULLWIDTH
    CurrencyChinese = 42, // IS_CURRENCY_CHINESE
    Bopomofo = 43, // IS_BOPOMOFO
    Hiragana = 44, // IS_HIRAGANA
    KatakanaHalfWidth = 45, // IS_KATAKANA_HALFWIDTH
    KatakanaFullWidth = 46, // IS_KATAKANA_FULLWIDTH
    Hanja = 47, // IS_HANJA


    // special input scopes for ITfInputScope
    PhraseList = -1, // IS_PHRASELIST
    RegularExpression = -2, // IS_REGULAREXPRESSION
    Srgs = -3, // IS_SRGS
    Xml = -4 // IS_XML
}