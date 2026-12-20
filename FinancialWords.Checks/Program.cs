using FinancialWords.Core;

var cases = new (string Amount, string Currency, bool Formal, string Expected)[]
{
    ("0", "USD", false, "zero US dollars"),
    ("1", "USD", false, "one US dollar"),
    ("21.01", "USD", false, "twenty-one US dollars and one cent"),
    ("0.005", "JOD", false, "zero Jordanian dinars and five fils"),
    ("125.500", "JOD", true, "one hundred twenty-five Jordanian dinars and five hundred fils only"),
    ("-0.50", "SAR", false, "minus zero Saudi riyals and fifty halalas"),
    ("-0.000", "JOD", true, "zero Jordanian dinars only"),
    ("1000000001.10", "usd", false, "one billion one US dollars and ten cents")
};

foreach (var (amount, currency, formal, expected) in cases)
{
    var actual = AmountFormatter.ToEnglish(amount, currency, formal);
    if (actual != expected)
        throw new InvalidOperationException($"Expected '{expected}' for {amount} {currency}, got '{actual}'.");
}

Reject<FormatException>(() => AmountFormatter.ToEnglish("1.005", "USD"));
Reject<FormatException>(() => AmountFormatter.ToEnglish("1,002.50", "USD"));
Reject<FormatException>(() => AmountFormatter.ToEnglish("1e3", "USD"));
Reject<ArgumentException>(() => AmountFormatter.ToEnglish("1", "ZZZ"));
Reject<ArgumentOutOfRangeException>(() => AmountFormatter.ToEnglish("1000000000000", "USD"));
Reject<ArgumentOutOfRangeException>(() => AmountFormatter.ToEnglish("-1", "USD", formal: true));

var arabicCases = new (string Amount, string Currency, bool Formal, string Expected)[]
{
    ("0", "USD", false, "صفر دولار"),
    ("1", "JOD", false, "دينار واحد"),
    ("2", "JOD", false, "ديناران"),
    ("3", "JOD", false, "ثلاثة دنانير"),
    ("11", "JOD", false, "أحد عشر دينارًا"),
    ("21", "JOD", false, "واحد وعشرون دينارًا"),
    ("٠٫٠٠٥", "JOD", true, "فقط صفر دينار وخمسة فلوس لا غير"),
    ("1.03", "SAR", false, "ريال واحد وثلاث هللات"),
    ("1.12", "SAR", false, "ريال واحد واثنتا عشرة هللةً"),
    ("2000", "JOD", false, "ألفا دينار"),
    ("2001", "JOD", false, "ألفان ودينار واحد"),
    ("1000000001", "USD", false, "مليار ودولار واحد")
};

foreach (var (amount, currency, formal, expected) in arabicCases)
{
    var actual = AmountFormatter.ToArabic(amount, currency, formal);
    if (actual != expected)
        throw new InvalidOperationException($"Expected '{expected}' for {amount} {currency}, got '{actual}'.");
}

Console.WriteLine("Passed 26 amount formatting checks.");

static void Reject<TException>(Action operation) where TException : Exception
{
    try
    {
        operation();
    }
    catch (TException)
    {
        return;
    }

    throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
}

