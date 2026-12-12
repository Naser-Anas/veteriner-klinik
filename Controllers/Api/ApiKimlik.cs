namespace VeterinerKlinik.Controllers.Api
{
    // API uclari iki yolla giris kabul eder:
    //  - "Identity.Application": tarayicidaki cookie (Randevu Al sayfasindaki jQuery istekleri)
    //  - "Identity.Bearer": "Authorization: Bearer <token>" basligi (Postman, curl, MCP istemcileri)
    // Bu isimler IdentityConstants.ApplicationScheme ve IdentityConstants.BearerScheme degerleridir.
    // Attribute icinde sabit (const) kullanmak zorunlu oldugu icin burada metin olarak yazdik.
    public static class ApiKimlik
    {
        public const string Semalar = "Identity.Application,Identity.Bearer";
    }
}
