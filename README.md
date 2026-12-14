# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | G211210583 |
| **Ad Soyad** | Anas Naser |
| **E-posta** | anas.naser@ogr.sakarya.edu.tr |
| **Ders Grubu** | 2. Öğretim A |
| **GitHub** | https://github.com/Naser-Anas/veteriner-klinik |

Sakarya Üniversitesi — Web Programlama Dersi Proje Ödevi (2026-2027 Güz)

---

## 1. Projenin Tanıtımı

Bu proje, ASP.NET Core MVC ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.

- **Üyeler** kayıt olup evcil hayvanlarını (fotoğraflı) ve aşı kayıtlarını yönetir. Hizmet ve tarih seçince
  uygun veterinerler ve boş saatler sayfa yenilenmeden (jQuery + REST API) listelenir, buradan randevu alınır.
- **Veterinerler** kendi panelinde sadece kendi randevularını görür; onaylar, reddeder ve muayene notu girerek tamamlar.
- **Admin**; klinik bilgisi, hizmetler, veterinerler (hangi hizmeti verdikleri), müsaitlik saatleri ve tüm randevuları
  yönetir, hizmet bazında ciro raporunu görür.

Randevu kuralları (`Services/RandevuServisi.cs`):

1. Geçmiş bir zamana randevu alınamaz.
2. Seçilen veteriner o hizmeti veriyor olmalıdır.
3. Bitiş zamanı = başlangıç + hizmet süresi (otomatik hesaplanır).
4. Randevu klinik çalışma saatleri içinde olmalıdır.
5. Randevu, veterinerin o günkü müsaitlik aralığına tamamen sığmalıdır.
6. Veterinerin reddedilmemiş başka bir randevusuyla çakışamaz (`yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic`).
7. Aynı hayvanın aynı saatte başka randevusu olamaz.
8. Randevu "Bekliyor" durumunda oluşur, ücret hizmetten kopyalanır (sonradan fiyat değişse de randevu ücreti değişmez).

Randevu durumları (renkli rozetlerle): Bekliyor (sarı) → Onaylandı (yeşil) / Reddedildi (kırmızı) → Tamamlandı (gri)

Uygulama ayrıca kendi işlevlerini yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector) çağırabileceği
araçlar olarak sunan bir **MCP sunucusu** içerir (bkz. Bölüm 8).

## 2. Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- SQLite + Entity Framework Core 10 (Code First, Migration), LINQ
- ASP.NET Core Identity (cookie + bearer token)
- ModelContextProtocol.AspNetCore 2.4.1 (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation (istemci tarafı doğrulama)

Proje yapısı:

```
Areas/Admin/      Admin paneli (Klinik, Hizmet, Veteriner, Musaitlik, Randevu, Rapor)
Controllers/      Hesap, EvcilHayvan, AsiKaydi, Randevu, VeterinerPanel
Controllers/Api/  REST API uçları
Data/             AppDbContext ve SeedData (başlangıç verileri)
Dtos/             API'nin döndürdüğü veri nesneleri
Mcp/              MCP araçları (VeterinerAraclari.cs)
Models/           Entity sınıfları
Services/         İş kuralları: RandevuServisi, AsiServisi, RaporServisi
ViewModels/       Form modelleri
```

İş kuralları sadece `Services` klasöründedir; MVC controller'ları, REST API ve MCP araçları aynı servisleri kullanır.

## 3. Kurulum ve Çalıştırma

Gereken: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/Naser-Anas/veteriner-klinik.git
cd veteriner-klinik
dotnet run
```

Tarayıcıda: http://localhost:5079

İlk çalıştırmada `veteriner.db` (SQLite) dosyası otomatik oluşturulur, migration'lar uygulanır ve örnek veriler
(roller, admin, klinik, 5 hizmet, 3 veteriner, müsaitlikler, örnek üye) eklenir. Veritabanını sıfırlamak için
uygulamayı kapatıp `veteriner.db` dosyasını silmek yeterlidir.

Bağlantı dizesi `appsettings.json` içindedir. SQLite dosya tabanlı olduğu için parola içermez; parola gerektiren bir
veritabanında bağlantı dizesi `dotnet user-secrets` ile saklanmalıdır.

## 4. Roller ve Test Hesapları

| Rol | E-posta | Şifre | Yetkiler |
|---|---|---|---|
| Admin | `g211210583@sakarya.edu.tr` | `sau` | Admin paneli, tüm randevular, rapor |
| Veteriner | `ayse@vetklinik.com` | `vet123` | Veteriner paneli (Muayene, Aşı, Tıraş ve Bakım) |
| Veteriner | `mehmet@vetklinik.com` | `vet123` | Veteriner paneli (Muayene, Kısırlaştırma, Diş Temizliği) |
| Veteriner | `zeynep@vetklinik.com` | `vet123` | Veteriner paneli (Muayene, Aşı, Diş Temizliği) |
| Üye | `uye@test.com` | `uye123` | Örnek hayvan "Pamuk" ve aşı kayıtları hazır |

Yeni üyeler "Kayıt Ol" sayfasından kayıt olur ve otomatik olarak **Uye** rolünü alır.

Güvenlik:

- Her kullanıcı sadece kendi hayvanlarını, aşılarını ve randevularını görür. Başka birinin kaydının Id'si adres
  çubuğuna yazılırsa **404** döner (IDOR koruması).
- Veteriner sadece kendi randevularını yönetir; aşı kayıtlarına sadece randevusunu onayladığı hayvanlar için erişir.
- Tüm formlarda `[ValidateAntiForgeryToken]`, istemci ve sunucu tarafı doğrulama ve `[Bind]` (overposting koruması) vardır.

## 5. Veritabanı Modeli

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibidir"
    Kullanici ||--o| Veteriner : "giris hesabi"
    EvcilHayvan ||--o{ AsiKaydi : "asilari"
    EvcilHayvan ||--o{ Randevu : "randevulari"
    Veteriner ||--o{ VeterinerHizmet : ""
    Hizmet ||--o{ VeterinerHizmet : ""
    Veteriner ||--o{ Musaitlik : "calisma saatleri"
    Veteriner ||--o{ Randevu : ""
    Hizmet ||--o{ Randevu : ""

    Kullanici {
        string Id PK
        string Email
        string Ad
        string Soyad
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        string Aciklama
    }
    Veteriner {
        int Id PK
        string Ad
        string Soyad
        string UzmanlikAlani
        string KullaniciId FK
    }
    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        double Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
    }
```

| Tablo | Açıklama |
|---|---|
| **Kullanici** | Identity kullanıcısı (AspNetUsers). Ad ve Soyad alanları eklendi. Rolleri: Admin, Veteriner, Uye |
| **Klinik** | Kliniğin adı, adresi, telefonu ve çalışma saatleri (tek kayıt) |
| **Hizmet** | Muayene, aşı, kısırlaştırma vb. Süre (dk) randevu bitişini, ücret randevu ücretini belirler |
| **Veteriner** | Veteriner bilgisi; giriş yapabilmesi için bir Kullanici hesabına bağlıdır |
| **VeterinerHizmet** | Çoka-çok ara tablo: hangi veteriner hangi hizmeti verir (birleşik anahtar) |
| **Musaitlik** | Veterinerin haftanın hangi günü hangi saatler arasında çalıştığı |
| **EvcilHayvan** | Üyenin hayvanı; SahipId ile sahibine bağlıdır |
| **AsiKaydi** | Hayvanın yapılan aşıları ve sonraki doz tarihi |
| **Randevu** | Hayvan + veteriner + hizmet + zaman. Durum: Bekliyor, Onaylandi, Reddedildi, Tamamlandi |

## 6. Ekran Görüntüleri

**Ana sayfa:** klinik bilgisi, hizmetler (süre ve ücret) ve veteriner hekimler

![Ana sayfa](docs/img/anasayfa.jpg)

**Randevu Al:** hizmet ve tarih seçilince uygun veterinerler ve boş saatler jQuery ile REST API'den (`/api/veterinerler/uygun`) sayfa yenilenmeden gelir

![Randevu Al](docs/img/randevu-al.jpg)

**Randevularım:** durumlar renkli rozetlerle gösterilir (Bekliyor sarı, Onaylandı yeşil, Reddedildi kırmızı, Tamamlandı gri)

![Randevularım](docs/img/randevularim.jpg)

**Evcil hayvan detayı:** yaklaşan aşılar ve aşı geçmişi

![Hayvan detay](docs/img/hayvan-detay.jpg)

**Veteriner paneli:** veteriner sadece kendi randevularını görür; onaylar, reddeder, muayene notu girer

![Veteriner paneli](docs/img/veteriner-paneli.jpg)

**Admin paneli**

![Admin paneli](docs/img/admin-paneli.jpg)

**Admin - Veterinerler:** uzmanlık alanı ve verebildiği hizmetler

![Admin veterinerler](docs/img/admin-veterinerler.jpg)

**Admin - Randevular:** duruma göre filtreleme, onay / red

![Admin randevular](docs/img/admin-randevular.jpg)

**Rapor:** hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy + Sum)

![Rapor](docs/img/rapor.jpg)

**MCP Inspector:** MCP istemcisi olan MCP Inspector, `uye@test.com` hesabının bearer token'ı ile `http://localhost:5079/mcp` adresine bağlandı. Sol tarafta sunucunun 4 aracı listeleniyor. `asi_takvimi` aracı `hayvanAdi = Pamuk` ile çağrıldı ve Pamuk'un yaklaşan ve geçmiş aşıları döndü.

![MCP Inspector](docs/img/mcp-inspector.jpg)

## 7. REST API Uçları

API iki yolla giriş kabul eder: tarayıcıdaki **cookie** (siteye giriş yapmışken) veya
`Authorization: Bearer <token>` başlığı (token `POST /api/hesap/token` ile alınır).

| Metot | Adres | Yetki | Açıklama | Cevap kodları |
|---|---|---|---|---|
| POST | `/api/hesap/token` | Herkes | E-posta/şifre ile bearer token alır | 200, 400, 401 |
| GET | `/api/veterinerler?uzmanlik=Cerrahi` | Herkes | Veterinerler (uzmanlığa göre LINQ filtresi) | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Tek veteriner | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21` | Herkes | O gün bu hizmet için uygun veterinerler ve boş saatler | 200, 404 |
| GET | `/api/hayvanlar/{id}/asilar` | Sahibi, ilgili veteriner, Admin | Geçmiş ve yaklaşan aşılar | 200, 401, 403, 404 |
| POST | `/api/randevular` | Uye | Randevu oluşturur (tüm kurallar kontrol edilir) | 201, 400, 401, 403 |
| GET | `/api/randevular/{id}` | Uye (kendi randevusu) | Randevu bilgisi | 200, 401, 404 |
| GET | `/api/raporlar/hizmet-ozet?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy + Sum) | 200, 400, 401, 403 |

Örnek: uygun saatler

```http
GET /api/veterinerler/uygun?hizmetId=2&tarih=2026-12-22
```

```json
[
  { "veterinerId": 1, "adSoyad": "Ayşe Yılmaz", "uzmanlikAlani": "Küçük Hayvan, Dermatoloji",
    "saatler": ["09:00", "09:15", "09:30", "..."] },
  { "veterinerId": 3, "adSoyad": "Zeynep Kaya", "uzmanlikAlani": "Egzotik Hayvan, Küçük Hayvan",
    "saatler": ["10:00", "10:15", "..."] }
]
```

Örnek: randevu oluşturma

```http
POST /api/randevular
Authorization: Bearer <token>
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 2, "baslangicZamani": "2026-12-21T14:00:00" }
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5079/api/Randevular/6

{ "id": 6, "hayvanAdi": "Pamuk", "hizmetAdi": "Muayene", "veterinerAdi": "Mehmet Demir",
  "baslangicZamani": "2026-12-21T14:00:00", "bitisZamani": "2026-12-21T14:20:00",
  "ucret": 500, "durum": "Bekliyor" }
```

Çakışma olursa:

```http
HTTP/1.1 400 Bad Request

{ "mesaj": "Mehmet Demir 14:00 - 14:20 arasında başka bir randevuda. Lütfen başka bir saat seçin." }
```

## 8. MCP Sunucusu

MCP (Model Context Protocol), yapay zekâ asistanlarının dış uygulamaların işlevlerini "araç" olarak çağırmasını
sağlayan açık bir protokoldür. Bu projede MCP sunucusu web uygulamasının içinde `/mcp` adresinde çalışır
(HTTP, stateless) ve **bearer token** ile korunur: token'ı olmayan istek 401 alır, her araç sadece token sahibinin
kendi verilerine erişir. Araçlar iş kurallarını tekrar yazmaz, `RandevuServisi` ve `AsiServisi`'ni çağırır.

| Araç | Parametreler | Açıklama |
|---|---|---|
| `hayvanlarim` | – | Kullanıcının kayıtlı evcil hayvanlarını listeler |
| `asi_takvimi` | `hayvanAdi` | Hayvanın geçmiş ve yaklaşan aşıları ("Pamuk'un bir sonraki aşısı ne zaman?") |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün hizmet için uygun veterinerler ve boş saatler |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` (yyyy-MM-dd HH:mm) | "Bekliyor" durumunda randevu oluşturur (**veri yazan araç**); uygun değilse nedenini döner |

### 8.1 Token alma

```bash
curl -X POST http://localhost:5079/api/hesap/token \
  -H "Content-Type: application/json" \
  -d '{"eposta":"uye@test.com","sifre":"uye123"}'
```

Cevaptaki `accessToken` değeri kopyalanır (1 saat geçerlidir).

### 8.2 MCP Inspector ile test

1. Uygulamayı çalıştırın: `dotnet run`
2. Başka bir terminalde: `npx @modelcontextprotocol/inspector`
3. Açılan sayfada (Inspector 2.x):
   - **Add Servers** ile yeni sunucu ekleyin: Transport **streamable-http**, URL `http://localhost:5079/mcp`
   - Sunucu kartındaki **Settings → Custom Headers → + Add Header**: `Authorization` = `Bearer <accessToken>`
4. Kartın sağ üstündeki anahtarla bağlanın (**Connected**), üstteki **Tools** sekmesinde 4 araç görünür.
5. Örnek: `asi_takvimi` aracını seçip `hayvanAdi = Pamuk` yazın ve **Execute Tool**'a basın.

### 8.3 Claude Desktop ile kullanım

Claude Desktop yapılandırma dosyasına (`claude_desktop_config.json`) eklenir:

```json
{
  "mcpServers": {
    "veteriner-klinik": {
      "command": "npx",
      "args": [
        "mcp-remote",
        "http://localhost:5079/mcp",
        "--header",
        "Authorization: Bearer <accessToken>"
      ]
    }
  }
}
```

Claude Desktop yeniden başlatıldıktan sonra örneğin şu sorular sorulabilir:
"Hayvanlarımı listele", "Pamuk'un bir sonraki aşısı ne zaman?",
"21 Aralık'ta muayene için boş saat var mı?", "Pamuk için 21 Aralık 15:00'e Mehmet Demir'den muayene randevusu al".

## 9. Teslim

SABİS'e yüklenen `.txt` dosyası üç satırdır: öğrenci numarası, adı soyadı ve bu deponun GitHub adresi.

Not: Ders hocamızın izniyle, ilk commit'lerin tarihleri sonradan düzenlenmiştir (geçmiş tarihli commit).
