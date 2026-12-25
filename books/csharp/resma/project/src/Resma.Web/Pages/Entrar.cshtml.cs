using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class EntrarModel(SignInManager<Usuario> login, IWebHostEnvironment ambiente) : PageModel
{
    public bool Estudo => ambiente.IsDevelopment();
    public string? Erro { get; set; }

    public async Task<IActionResult> OnPostSairAsync()
    {
        await login.SignOutAsync();
        return Redirect("/entrar");
    }

    public async Task<IActionResult> OnPostAsync(string nome, string? senha)
    {
        if (!string.IsNullOrWhiteSpace(nome))
        {
            if (Estudo)
            {
                var u = await login.UserManager.FindByNameAsync(nome.Trim());
                if (u != null)
                {
                    await login.SignInAsync(u, false);
                    return Redirect("/mesa");
                }
            }
            else if ((await login.PasswordSignInAsync(nome.Trim(), senha ?? "", false, true)).Succeeded)
                return Redirect("/mesa");
        }
        Response.StatusCode = 401;
        Erro = Estudo ? "Escolha um dos nomes de estudo." : "Confira seu nome e sua senha.";
        return Page();
    }
}
