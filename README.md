# بالحروف — التفقيط المالي والتحقق من المبالغ

**In Words — Multilingual Amount Conversion and Verification**

[جرّب بالحروف | Try In Words](https://in-words.onrender.com/)

محرك تفقيط مالي وواجهة Blazor وواجهة REST على .NET 10. يدعم العربية والإنجليزية الأمريكية والفرنسية والإسبانية، وعملات JOD وUSD وSAR وEUR وAED وKWD وBHD وOMR وQAR وJPY.

## صور من التطبيق

### مقارنة المبالغ على الكمبيوتر

![مقارنة المبلغ المدخل بالمبلغ المستخرج من النص في الوضع الداكن](docs/screenshots/desktop-comparison.png)

### التفقيط على الهاتف

<img src="docs/screenshots/mobile-conversion.jpg" alt="تحويل مبلغ بالدينار الأردني إلى حروف على الهاتف" width="360">

## التشغيل محليًا

يتطلب ‎.NET 10 SDK. من مجلد المشروع:

    dotnet run --project FinancialWords.Web --urls http://localhost:5278

افتح http://localhost:5278. اختر التحويل أو التفقيط العكسي أو المقارنة. بعد تحويل مبلغ غير سالب، اختر «معاينة شيك»، ثم «طباعة أو حفظ PDF» واستخدم خيار الحفظ من نافذة الطباعة.

## REST API

تعريف OpenAPI متاح على http://localhost:5278/openapi/v1.json. أرسل JSON باستخدام POST.

| المسار | مثال للطلب |
| --- | --- |
| /api/v1/format | {"amount":"125.500","currency":"JOD","language":"ar","formal":true} |
| /api/v1/parse | {"text":"ديناران","currency":"JOD","language":"ar"} |
| /api/v1/compare | {"amount":"125.500","text":"مئة وخمسة وعشرون دينارًا","currency":"JOD","language":"ar"} |

اللغات المقبولة ar وen وen-US وfr وfr-FR وes وes-ES. يرجع التفقيط العكسي parsed أو review. ترجع المقارنة match أو mismatch أو review؛ وقيمة difference هي الفرق المطلق. المبالغ والفرق تُرجع كنص عشري ثابت الدقة. الإدخال غير الصالح، مثل الكسور الزائدة عن دقة العملة، يرجع HTTP 400.

التفقيط العكسي يدعم قوالب المحرك الأساسية مع تجاهل فروق المسافات وحالة الأحرف وعلامات التشكيل، ويدعم صيغة «مائة». الصياغات الحرة التي لا يتعرف عليها المحرك تحتاج مراجعة. الحد الأعلى للجزء الصحيح 999,999,999,999. تُقبل الأرقام اللاتينية والعربية والفارسية والفاصل العشري العادي أو العربي.

## الاختبارات

    dotnet test
    dotnet run --project FinancialWords.Checks

اختبارات xUnit تغطي أمثلة لغوية واختبارات ذهاب وإياب وحدود الخانات والمراتب. اختبارات التكامل تشغّل التطبيق داخل TestServer وتتحقق من HTML والملفات الثابتة وOpenAPI وعمليات REST.


