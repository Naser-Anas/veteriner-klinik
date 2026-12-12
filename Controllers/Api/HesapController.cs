using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers.Api
{
    // POST /api/hesap/token istek govdesi
    public class TokenIstegiDto
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        public string Sifre { get; set; } = string.Empty;
    }

    // MCP istemcileri ve API'yi tarayici disindan kullananlar icin token alma ucu.
    // Cookie tarayicida calisir; Claude Desktop / MCP Inspector gibi programlar ise
    // her istekte "Authorization: Bearer <token>" basligi gonderir.
    [ApiController]
    [Route("api/[controller]")]
    public class HesapController : ControllerBase
    {
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;
        private readonly SignInManager<Kullanici> _girisYoneticisi;

        public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
        {
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _girisYoneticisi = girisYoneticisi;
        }

        // POST /api/hesap/token
        // Govde: { "eposta": "uye@test.com", "sifre": "abc" }
        // Cevap: { "tokenType": "Bearer", "accessToken": "...", "expiresIn": 3600, "refreshToken": "..." }
        [HttpPost("token")]
        public async Task<IActionResult> Token(TokenIstegiDto istek)
        {
            var kullanici = await _kullaniciYoneticisi.FindByEmailAsync(istek.Eposta);

            // Kullanici yoksa veya sifre yanlissa ayni mesaj: hangisinin yanlis oldugunu soylemiyoruz.
            if (kullanici == null || !await _kullaniciYoneticisi.CheckPasswordAsync(kullanici, istek.Sifre))
            {
                return Unauthorized(new { mesaj = "E-posta veya şifre hatalı." });   // 401
            }

            // Kullanicinin bilgilerini ve rollerini iceren kimlik (ClaimsPrincipal) olusturulur.
            var kimlik = await _girisYoneticisi.CreateUserPrincipalAsync(kullanici);

            // Bearer semasi ile "giris yap": Identity bu kimligi sifreleyip token'a cevirir
            // ve cevap olarak JSON (accessToken, expiresIn ...) yazar. Ayrica bir paket gerekmez.
            return SignIn(kimlik, IdentityConstants.BearerScheme);
        }
    }
}
