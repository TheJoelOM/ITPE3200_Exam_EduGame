using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using EduGameMVC.Models;

namespace EduGameMVC.Controllers;

/// <summary>
/// Shows the start page and the error page.
/// </summary>
public class HomeController : Controller
{
    /// <summary>
    /// Start page where the player chooses an adventure.
    /// </summary>
    public IActionResult Index()
    {
        return View();
    }

    /// <summary>
    /// Error page used in production when an unhandled exception happens.
    /// </summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
