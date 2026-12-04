# 💎 PrismPSD

<div align="center">

<img src="src/PsdQuickExporter/Assets/logo-dark.png" alt="PrismPSD Logo" width="120" />

### أداة ويندوز سريعة وخفيفة لتحويل ملفات الفوتوشوب (PSD) إلى PNG و JPG بضغطة زر وبدون الحاجة لفتح Photoshop!
**A fast, lightweight Windows desktop utility to batch-export `.psd` files to PNG and JPG instantly — without opening Adobe Photoshop.**

[![.NET 10](https://img.shields.io/badge/.NET-10.0-purple.svg?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011%20(64--bit)-0078D6.svg?style=flat-square&logo=windows)](https://microsoft.com/windows)
[![UI Framework](https://img.shields.io/badge/UI-WPF-512BD4.svg?style=flat-square)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Engine](https://img.shields.io/badge/Engine-Magick.NET-orange.svg?style=flat-square)](https://github.com/dlemstra/Magick.NET)
[![License](https://img.shields.io/badge/License-MIT%20%2F%20Free%20for%20Allah-2ea44f.svg?style=flat-square)](#-صدقة-جارية-لوجه-الله-تعالى)

</div>

---

## 📖 جدول المحتويات (Table of Contents)
1. [🌟 المشكلة والحل](#-المشكلة-والحل)
2. [✨ أهم المميزات](#-أهم-المميزات)
3. [📥 التحميل والتشغيل](#-التحميل-والتشغيل)
4. [🖱️ طريقة الاستخدام](#-طريقة-الاستخدام)
5. [🛠️ البناء والتطوير من الكود المصدري](#️-البناء-والتطوير-من-الكود-المصدري)
6. [🏗️ التقنيات والهيكلة (Architecture & Tech Stack)](#️-التقنيات-والهيكلة-architecture--tech-stack)
7. [🤲 صدقة جارية](#-صدقة-جارية-لوجه-الله-تعالى)

---

## 🌟 المشكلة والحل

كم مرة احتجت تحول ملف تصميم `.psd` (أو عشرات الملفات مرة واحدة) لصورة `.png` أو `.jpg` عشان تبعتها لعميل أو ترفعها على موقع، واضطريت تفتح **Adobe Photoshop** وتستنى وقت طويل لمجرد إنك تعمل Export؟

**PrismPSD** بتحل المشكلة دي تماماً:
- تفتح الأداة، تسحب الملفات أو تعمل **كليك يمين** على ملفات الـ PSD من الويندوز مباشرة، وفي ثواني الصور بتكون جاهزة بنفس الأبعاد والجودة!

---

## ✨ أهم المميزات

- ⚡ **تحويل فوري بدون Photoshop:** يقرأ ملفات `.psd` مباشرة باستخدام محرك `Magick.NET` (ImageMagick) مع الحفاظ الكامل على الأبعاد الأصلية.
- 🎨 **معالجة تلقائية للألوان (CMYK → sRGB):** لو ملف التصميم بصيغة CMYK للطباعة، الأداة بتحوله تلقائياً لـ sRGB عشان الألوان تطلع مظبوطة على الشاشات والويب.
- 📦 **دعم الصيغ المتعددة:**
  - **PNG:** جودة كاملة بدون فقدان (Lossless) مع الحفاظ على الشفافية.
  - **JPG:** تحكم في الجودة من `50%` إلى `100%` مع `4:4:4` chroma sampling، وتحويل الخلفية الشفافة تلقائياً إلى أبيض.
  - **Both:** استخراج النسختين (PNG + JPG) معاً بضغطة واحدة.
- 🚀 **معالجة متوازية فائقة السرعة (Multi-Core Batch Export):** بيستخدم كل أنوية المعالج (`Parallel.ForEach`) لتصدير عشرات الملفات في وقت قياسي مع شريط تقدم لحظي.
- 🟢 **وضع التصدير التلقائي (Ready Mode):** لو فعّلت زر **Ready**، أي ملفات تسحبها أو ترسلها للأداة بتتحول تلقائياً فور وصولها وتنضف القائمة لوحدها!
- 🖱️ **دمج كامل مع كليك يمين الويندوز (Windows Explorer Integration):** بضغطة واحدة على زر `Install Right-Click` تقدر تستخدم:
  - **Right-click `.psd` → Export with PrismPSD** (يدعم تحديد أكثر من ملف معاً).
  - **Send To → PrismPSD**.
  - **Open With → PrismPSD**.
- 🔗 **نافذة واحدة ذكية (Single-Instance + Named Pipes):** لو بعت ملفات من كليك يمين والأداة مفتوحة بالفعل، الملفات بتتضاف تلقائياً لنفس النافذة بدون ما يفتح نسخ مكررة من البرنامج.
- 📂 **مرونة في مكان الحفظ:** احفظ الصور في نفس مجلد الملف الأصلي أو اختار مجلد مخصص، مع زر **Open Folder** لفتح مجلد النتيجة فوراً.
- 🌗 **وضع ليلي ونهاري (Dark & Light Mode):** تصميم عصري مريح للعين مع حفظ إعداداتك تلقائياً في `%AppData%\PrismPSD\settings.json`.

---

## 📥 التحميل والتشغيل

تقدر تحمل النسخة الجاهزة للتشغيل مباشرة من صفحة الإصدارات:
👉 **[تحميل أحدث إصدار (Latest Release)](https://github.com/M7MD-ox/PrismPSD/releases/latest)**

1. حمّل ملف الـ `.zip` وفك الضغط في أي مجلد.
2. شغّل ملف **`PrismPSD.exe`**.
3. *(اختياري ومُوصى به)* اضغط على زر **`Install Right-Click`** داخل البرنامج عشان يظهرلك في قائمة كليك يمين الويندوز لأي ملف `.psd`.

---

## 🖱️ طريقة الاستخدام

1. **إضافة الملفات:** اسحب ملفات `.psd` (أو مجلد كامل) وأفلتها داخل نافذة البرنامج، أو اضغط **Add Files**، أو استخدم كليك يمين على الملفات من الويندوز ← **Export with PrismPSD**.
2. **اختيار الصيغة:** حدد **JPG** أو **PNG** أو **Both** (ويمكنك ضبط جودة الـ JPG من الشريط أو الإعدادات).
3. **التصدير:** اضغط **Export** (أو فعّل **Ready** للتصدير التلقائي بمجرد إضافة الملفات).
4. **فتح النتيجة:** اضغط **Open Folder** للوصول للصور المُصدّرة مباشرة.

---

## 🛠️ البناء والتطوير من الكود المصدري

### المتطلبات (Prerequisites)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- نظام تشغيل Windows 10 أو Windows 11 (x64)

### أوامر التشغيل والاختبار
```powershell
# استنساخ المشروع
git clone https://github.com/M7MD-ox/PrismPSD.git
cd PrismPSD

# تشغيل الاختبارات
dotnet test

# تشغيل التطبيق
dotnet run --project src/PsdQuickExporter/PsdQuickExporter.csproj
```

### نشر نسخة جاهزة (Publish for Windows x64)
```powershell
dotnet publish src/PsdQuickExporter/PsdQuickExporter.csproj -c Release -r win-x64 --self-contained false -o ./publish
```

---

## 🏗️ التقنيات والهيكلة (Architecture & Tech Stack)

- **`src/PsdQuickExporter`**: تطبيق سطح المكتب (WPF على .NET 10).
  - **`Services/PsdExportService.cs`**: محرك تحويل الـ PSD إلى PNG/JPG باستخدام `Magick.NET-Q8-AnyCPU`، مع دعم التحويل المتوازي ومعالجة CMYK → sRGB.
  - **`Services/SendToInstaller.cs`**: تسجيل اختصارات الويندوز (`SendTo`، `SystemFileAssociations\.psd\shell`، `Open With`) في `HKEY_CURRENT_USER` بدون الحاجة لصلاحيات Admin.
  - **`App.xaml.cs`**: إدارة النسخة الواحدة (`Mutex`) واستقبال الملفات من النوافذ الأخرى عبر `NamedPipeServerStream`.
  - **`MainWindow.xaml` / `MainWindow.xaml.cs`**: الواجهة الرسومية، الثيمات (Dark/Light)، السحب والإفلات، وإدارة الإعدادات.
- **`tests/PsdQuickExporter.Tests`**: اختبارات xUnit للتحقق من جمع الملفات، دقة الأبعاد، وجودة التصدير.
- **`scripts/generate-app-icon`**: أداة مساعدة لتوليد أيقونة التطبيق (`app.ico`) بأحجام متعددة.

---

## 🤲 صدقة جارية لوجه الله تعالى

> ✨ **هذه الأداة مجانية ومفتوحة المصدر بالكامل لوجه الله تعالى، ولا نرجو منكم سوى الدعاء الصالح بظهر الغيب وللوالدين.**  
> *نسأل الله أن ينفع بها كل من يستخدمها وأن تكون عوناً وتيسيراً على الجميع.*  
> *وأتبرأ أمام الله من أي استخدام خاطئ أو مخالف لشرع الله.*

---

<div align="center">
صُنعت لتوفير الوقت والجهد — لوجه الله تعالى.
</div>
