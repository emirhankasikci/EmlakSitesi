\# Emlak Portföy Yönetim Sistemi (ASP.NET Core MVC)



Konut ve arsa ilanlarının yönetimi, rol tabanlı yetkilendirme, yönetici onayı sonrası belge yükleme, Excel/PDF raporlama ve Soft Delete (Çöp Kutusu / Geri Yükleme) mekanizmalarını içeren web uygulamasıdır.



\## Öne Çıkan Özellikler



\- \*\*Rol Tabanlı Yetkilendirme:\*\* Site Kurucusu, Yönetici (Admin) ve Üye hiyerarşisi

\- \*\*Dinamik Kategori ve Helper Tablolar:\*\* Konut ve Arsa seçimine göre değişen form ve filtre ağı

\- \*\*Düzenli Controller Mimarisi:\*\* Ortak sorgu, filtre (`IlanFiltre`), dosya yükleme ve yetki kontrolleri (`\[GirisGerekli]`, `\[YonetimGerekli]`) `BaseController` altında; Excel/PDF raporları `ExcelHelper` ve `PdfHelper` sınıflarında

\- \*\*Onay Sonrası Belge Yükleme:\*\* Yönetici başvuruyu onayladıktan sonra açılan belge yükleme alanı (`.pdf, .docx, .xlsx, .jpg, .png`, maksimum 5 MB)

\- \*\*Soft Delete ve Çöp Kutusu:\*\* İlan ve başvurular fiziksel olarak silinmek yerine `IsDeleted = true` ve `DeletedAt` ile işaretlenir; yönetici Çöp Kutusu sayfasından geri yükleyebilir



\## Kullanılan Teknolojiler



\- ASP.NET Core MVC (C#)

\- Entity Framework Core

\- SQL Server (SSMS)

\- Bootstrap 5 \& Bootstrap Icons

\- ClosedXML (`.xlsx` raporlama)

\- QuestPDF (`.pdf` raporlama)



\## Yerel Kurulum ve Çalıştırma



1\. Depoyu klonlayın:

&#x20;  ```bash

&#x20;  git clone \[https://github.com/](https://github.com/)<kullanici-adin>/EmlakSitesi.git

&#x20;  ```

2\. `EmlakSitesi.slnx` dosyasını Visual Studio ile açın ve NuGet paketlerinin (`ClosedXML`, `QuestPDF`, Entity Framework Core) geri yüklendiğinden emin olun.

3\. SQL Server üzerinde `EmlakDb` veritabanını ve tabloları oluşturun; `Ilanlar` ve `Basvurular` tablolarında `IsDeleted` (`BIT NOT NULL DEFAULT 0`) ve `DeletedAt` (`DATETIME NULL`) sütunlarının bulunduğunu doğrulayın.

4\. Yerel bağlantı dizenizi şifresiz (Windows Authentication) olacak şekilde `appsettings.Development.json` veya `appsettings.json` dosyasında kendi SQL Server sunucunuza göre tanımlayın.

5\. Visual Studio'da \*\*F5\*\* ile projeyi çalıştırın.

