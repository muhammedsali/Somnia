# Somnia Gizlilik Politikası / Privacy Policy

- **Local-First Veri Saklama:** Somnia kişisel verilerinizi (Notlar, Görevler, Takvim, Finans, Su, Odaklanma, Alışkanlıklar ve Hızlı Komutlar) yerel bilgisayarınızda `%LOCALAPPDATA%\Somnia\somnia.db` SQLite veritabanında ve ayarlarınızı `%APPDATA%\Somnia\settings.xml` dosyasında saklar.
- **Sıfır Telemetri:** Somnia herhangi bir analitik, telemetri veya üçüncü taraf takip verisi toplamaz ve dış sunuculara göndermez.
- **İsteğe Bağlı Google Entegrasyonu:** Kullanıcı kendi Google Cloud OAuth 2.0 masaüstü kimlik bilgilerini ekleyip açıkça **Google ile Bağlan** seçeneğini kullandığında, yalnızca kullanıcının etkinleştirdiği modüller (Google Calendar, Google Tasks, Google Drive `Somnia/Notlar`) doğrudan kullanıcının kendi Google hesabıyla eşitlenir. OAuth tokenları ve istemci kimlik bilgileri diskte Windows DPAPI (`CurrentUser`) ile şifrelenir.
