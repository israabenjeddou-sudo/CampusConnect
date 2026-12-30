using System.Diagnostics;
using CampusConnect.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusConnect.Models;

namespace CampusConnect.Controllers;

public class HomeController : Controller
{
    [Authorize]
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Administrator))
        {
            return RedirectToAction("Index", "Admin");
        }

        if (User.IsInRole(Roles.Coach))
        {
            return RedirectToAction("Index", "Coach");
        }

        return RedirectToAction("Index", "Member");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
