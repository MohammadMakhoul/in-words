const labels = {
    "brand": [
        "بالحروف",
        "In Words"
    ],
    "api": [
        "توثيق API",
        "API documentation"
    ],
    "heading": [
        "حوّل المبالغ إلى كلمات وتحقّق من تطابقها",
        "Convert and verify amounts in words."
    ],
    "modes": [
        "عملية التحويل",
        "Conversion mode"
    ],
    "format": [
        "رقم إلى نص",
        "Number to words"
    ],
    "parse": [
        "نص إلى رقم",
        "Words to number"
    ],
    "compare": [
        "التحقق من التطابق",
        "Check for a match"
    ],
    "language": [
        "لغة التفقيط",
        "Conversion language"
    ],
    "currency": [
        "العملة",
        "Currency"
    ],
    "amount": [
        "المبلغ بالأرقام",
        "Amount in numbers"
    ],
    "words": [
        "المبلغ بالحروف",
        "Amount in words"
    ],
    "formal": [
        "صياغة رسمية",
        "Formal wording"
    ],
    "submit": [
        "حوّل المبلغ",
        "Convert amount"
    ],
    "verify": [
        "تحقّق من التطابق",
        "Check amount"
    ],
    "result": [
        "النتيجة",
        "Result"
    ],
    "placeholder": [
        "بتظهر النتيجة هون بعد إدخال المبلغ.",
        "Your result will appear here."
    ],
    "expected": [
        "صياغة المبلغ المُدخل بالأرقام",
        "Wording for the amount entered in numbers"
    ],
    "copy": [
        "نسخ النتيجة",
        "Copy result"
    ],
    "preview": [
        "معاينة شيك",
        "Cheque preview"
    ],
    "sample": [
        "نموذج تجريبي",
        "Sample"
    ],
    "chequeAmount": [
        "المبلغ",
        "Amount"
    ],
    "print": [
        "طباعة أو حفظ PDF",
        "Print or save as PDF"
    ],
    "match": [
        "المبلغ متطابق",
        "The amounts match"
    ],
    "mismatch": [
        "في فرق بين المبلغ والنص",
        "The amounts differ"
    ],
    "review": [
        "النص بحاجة لمراجعة",
        "The wording needs review"
    ],
    "parsed": [
        "المبلغ المستخرج من النص",
        "Amount extracted from text"
    ],
    "difference": [
        "الفرق",
        "Difference"
    ],
    "copied": [
        "تم النسخ",
        "Copied"
    ],
    "selected": [
        "النص محدّد للنسخ",
        "Text selected for copying"
    ],
    "invalid": [
        "تحقّق من صيغة المبلغ وعدد الخانات العشرية. الصياغة الرسمية تتطلب مبلغًا غير سالب.",
        "Check the amount and decimal places. Formal wording requires a non-negative amount."
    ],
    "failure": [
        "تعذر إكمال الطلب. جرّب مرة ثانية.",
        "Could not complete the request. Try again."
    ],
    "offline": [
        "تعذر الاتصال بالخادم.",
        "Could not connect to the server."
    ],
    "example": ["جرّب مثالًا", "Try an example"],
    "entered": ["المبلغ المدخل", "Entered amount"],
    "dark": ["الوضع الداكن", "Dark mode"],
    "light": ["الوضع الفاتح", "Light mode"],
    "whole": [
        "المبلغ عدد صحيح",
        "Whole amounts only"
    ]
};
const currencyNames = new Intl.DisplayNames(["en"], { type: "currency" });
const field = id => document.getElementById(id);
const form = field("conversion");

if (form)
    initialize();

function initialize() {
    const tabs = [...document.querySelectorAll("[data-mode]")];
    const amount = field("amount");
    const words = field("words");
    const currency = field("currency");
    const language = field("language");
    const formal = field("formal");
    const result = field("result");
    const copy = field("copy");
    const chequeButton = field("show-cheque");
    const outputs = ["problem", "status", "comparison", "difference", "expected-label", "result", "result-actions", "cheque"];
    let mode = "format";
    let revision = 0;
    let uiLanguage = "ar";
    const toggle = field("ui-language");
    const theme = field("theme");
    const example = field("example");
    const arabicCurrencies = Array.from(currency.options, option => option.textContent);
    const copyLabel = copy.querySelector("[data-i18n]");
    const submitLabel = field("submit").querySelector("[data-i18n]");

    function t(key) {
        return labels[key][uiLanguage === "en" ? 1 : 0];
    }

    function translate(node, key) {
        node.dataset.i18n = key;
        node.textContent = t(key);
    }

    function updatePrecision() {
        const precision = Number(currency.selectedOptions[0].dataset.precision);
        amount.placeholder = precision === 0 ? "125" : "125." + "5".padEnd(precision, "0");
        field("precision").textContent = precision === 0 ? t("whole") :
            uiLanguage === "ar" ? "حتى " + precision + " خانات عشرية" : "Up to " + precision + " decimal places";
    }

    function setUiLanguage(next) {
        uiLanguage = next;
        const english = next === "en";
        document.documentElement.lang = next;
        document.documentElement.dir = english ? "ltr" : "rtl";
        document.title = t("brand");
        document.querySelectorAll("[data-i18n]").forEach(node => translate(node, node.dataset.i18n));
        document.querySelector(".modes").setAttribute("aria-label", t("modes"));
        field("cheque").setAttribute("aria-label", t("preview"));
        toggle.textContent = english ? "العربية" : "English";
        toggle.lang = english ? "ar" : "en";
        toggle.setAttribute("aria-label", english ? "تغيير لغة التطبيق إلى العربية" : "Switch app language to English");
        Array.from(currency.options).forEach((option, index) => {
            option.textContent = english ? currencyNames.of(option.value) + " (" + option.value + ")" : arabicCurrencies[index];
        });
        updatePrecision();
    }

    try {
        setUiLanguage(localStorage.getItem("financialwords-ui-language") === "en" ? "en" : "ar");
    } catch {
        setUiLanguage("ar");
    }

    toggle.addEventListener("click", () => {
        setUiLanguage(uiLanguage === "ar" ? "en" : "ar");
        try {
            localStorage.setItem("financialwords-ui-language", uiLanguage);
        } catch {
            // The current page can still switch languages when browser storage is disabled.
        }
    });

    function setTheme(dark) {
        document.documentElement.dataset.theme = dark ? "dark" : "light";
        translate(theme.querySelector("[data-i18n]"), dark ? "light" : "dark");
    }

    try {
        const savedTheme = localStorage.getItem("financialwords-theme");
        setTheme(savedTheme === "dark" || (savedTheme !== "light" && window.matchMedia("(prefers-color-scheme: dark)").matches));
    } catch {
        setTheme(false);
    }

    theme.addEventListener("click", () => {
        const dark = document.documentElement.dataset.theme !== "dark";
        setTheme(dark);
        try {
            localStorage.setItem("financialwords-theme", dark ? "dark" : "light");
        } catch {
            // The theme can still change when browser storage is disabled.
        }
    });

    function reset() {
        revision++;
        for (const id of outputs)
            field(id).hidden = true;
        field("placeholder").hidden = false;
        translate(copyLabel, "copy");
    }

    function direction() {
        return language.value === "ar" ? "rtl" : "ltr";
    }

    function show(id, value) {
        const node = field(id);
        node.textContent = value;
        node.hidden = false;
        return node;
    }

    async function request(operation, payload) {
        const response = await fetch("api/v1/" + operation, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ ...payload, currency: currency.value, language: language.value })
        });
        if (!response.ok) {
            if (response.status === 400)
                throw new Error("invalid");
            throw new Error("failure");
        }
        return response.json();
    }

    function report(error) {
        field("placeholder").hidden = true;
        const key = error instanceof TypeError ? "offline" : (Object.hasOwn(labels, error.message) ? error.message : "failure");
        const problem = show("problem", t(key));
        translate(problem, key);
    }

    function addAmount(id, label, value) {
        const container = show(id, "");
        const caption = document.createElement("span");
        translate(caption, label);
        container.append(caption, " ");
        const number = document.createElement("bdi");
        number.textContent = value + " " + currency.value;
        container.append(number);
    }

    for (const button of tabs) {
        button.addEventListener("click", () => {
            mode = button.dataset.mode;
            for (const tab of tabs)
                tab.setAttribute("aria-pressed", String(tab === button));

            field("amount-field").hidden = mode === "parse";
            field("words-field").hidden = mode === "format";
            field("formal-field").hidden = mode !== "format";
            amount.required = mode !== "parse";
            words.required = mode !== "format";
            example.hidden = mode !== "compare";
            translate(submitLabel, mode === "compare" ? "verify" : "submit");
            reset();
        });
    }

    form.addEventListener("input", () => {
        words.dir = direction();
        updatePrecision();
        reset();
    });

    form.addEventListener("submit", async event => {
        event.preventDefault();
        reset();
        const current = revision;
        const payload = {};
        if (mode !== "parse")
            payload.amount = amount.value;
        if (mode !== "format")
            payload.text = words.value;
        if (mode === "format")
            payload.formal = formal.checked;

        try {
            const response = await request(mode, payload);
            if (current !== revision)
                return;

            field("placeholder").hidden = true;
            if (["match", "mismatch", "review"].includes(response.status)) {
                const status = show("status", t(response.status));
                translate(status, response.status);
                status.className = "status " + response.status;
            }

            if (mode === "compare") {
                field("comparison").hidden = false;
                field("entered-amount").textContent = amount.value.trim() + " " + currency.value;
                field("parsed-amount").textContent = response.parsedAmount == null
                    ? "—" : response.parsedAmount + " " + currency.value;
                if (response.status === "mismatch")
                    addAmount("difference", "difference", response.difference);
                field("expected-label").hidden = false;
            }

            const text = response.text ?? response.amount ?? response.expectedText;
            if (text != null) {
                show("result", text).dir = mode === "parse" ? "ltr" : direction();
                field("result-actions").hidden = false;
                chequeButton.hidden = mode !== "format" || /^(?:minus|سالب|moins|menos) /.test(text);
            }
        } catch (error) {
            if (current === revision)
                report(error);
        }
    });

    example.addEventListener("click", async () => {
        reset();
        const current = revision;
        example.disabled = true;
        try {
            const response = await request("format", { amount: "125", formal: false });
            if (current !== revision)
                return;

            const precision = Number(currency.selectedOptions[0].dataset.precision);
            amount.value = precision === 0 ? "126" : "125." + "5".padEnd(precision, "0");
            words.value = response.text;
            words.dir = direction();
            form.requestSubmit();
        } catch (error) {
            if (current === revision)
                report(error);
        } finally {
            example.disabled = false;
        }
    });

    copy.addEventListener("click", async () => {
        try {
            await navigator.clipboard.writeText(result.textContent);
            translate(copyLabel, "copied");
        } catch {
            const range = document.createRange();
            range.selectNodeContents(result);
            window.getSelection().removeAllRanges();
            window.getSelection().addRange(range);
            translate(copyLabel, "selected");
        }
    });

    chequeButton.addEventListener("click", async () => {
        const current = revision;
        try {
            const response = await request("format", { amount: amount.value, formal: true });
            if (current !== revision)
                return;
            show("cheque-amount", amount.value.trim() + " " + currency.value);
            show("cheque-words", response.text).dir = direction();
            field("cheque").hidden = false;
            field("cheque").scrollIntoView({ block: "nearest" });
        } catch (error) {
            if (current === revision)
                report(error);
        }
    });

    field("print").addEventListener("click", () => window.print());
}




