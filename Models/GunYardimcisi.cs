namespace VeterinerKlinik.Models
{
    // DayOfWeek enum'u Ingilizce (Monday, Tuesday...). Ekranda Turkce gostermek icin kucuk yardimci.
    public static class GunYardimcisi
    {
        public static string TurkceAd(DayOfWeek gun)
        {
            switch (gun)
            {
                case DayOfWeek.Monday: return "Pazartesi";
                case DayOfWeek.Tuesday: return "Salı";
                case DayOfWeek.Wednesday: return "Çarşamba";
                case DayOfWeek.Thursday: return "Perşembe";
                case DayOfWeek.Friday: return "Cuma";
                case DayOfWeek.Saturday: return "Cumartesi";
                default: return "Pazar";
            }
        }

        // Formlardaki <select> icin gun listesi (Pazartesi'den baslar)
        public static List<DayOfWeek> HaftaninGunleri()
        {
            return new List<DayOfWeek>
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
            };
        }
    }
}
