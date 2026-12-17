using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Controllers
{
    public class ErrorController : Controller
    {
        [Route("Error")]
        [Route("Error/{code:int}")]
        public IActionResult Index(int code = 404)
        {
            Response.StatusCode = code is 403 or 404 or 500 ? code : 500;
            ViewBag.StatusCode = Response.StatusCode;
            return View();
        }
    }
}
