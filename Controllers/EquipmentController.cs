using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApplication37.Models;
using WebApplication37.Storage;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;

namespace WebApplication37.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EquipmentController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(EquipmentStorage.Load());
        }

        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var res = EquipmentStorage.Load()
                .FirstOrDefault(e => e.Id == id);

            if (res == null)
                return NotFound();
            return Ok(res);
        }

        [HttpGet("available")]
        public IActionResult AvailableEqs(bool rent = false)
        {
            var res = EquipmentStorage.Load()
                .Where(e => e.IsRented == rent);

            if (res == null)
                return NotFound();
            return Ok(res);
        }

        [HttpGet("rented")]
        public IActionResult RentedEqs(bool rent = true)
        {
            var res = EquipmentStorage.Load()
                .Where(e => e.IsRented == rent);

            if (res == null)
                return NotFound();
            return Ok(res);
        }

        [HttpGet("search")]
        public IActionResult SearchCategory([FromQuery] string category)
        {
            var res = EquipmentStorage.Load()
                .Where(e => e.Category == category);

            if (res.Any())
                return Ok(res);
            return Ok();
        }

        [HttpGet("filter")]
        public IActionResult SearchFilter([FromQuery] int maxPrice)
        {
            var res = EquipmentStorage.Load()
                .FirstOrDefault(e => e.PricePerDay <= maxPrice);

            if (res == null)
                return Ok();
            return Ok(res);
        }

        [HttpPost]
        public IActionResult AddEq([FromBody] Equipment eq)
        {
            var eqs = EquipmentStorage.Load();
            bool idExists = eqs.Any(x =>  x.Id == eq.Id);

            if (string.IsNullOrWhiteSpace(eq.Title) ||
                string.IsNullOrWhiteSpace(eq.Category) ||
                eq.PricePerDay >= 0)
                return BadRequest();
            if (idExists)
                return Conflict();

            eq.Id = eqs.Count == 0 ? 1 : eqs.Max(x => x.Id) + 1;
            eq.IsRented = false;
            eq.Renter = "";
            eq.RentalDays = 0;
            eqs.Add(eq);
            EquipmentStorage.Save(eqs);

            return Created($"/api/equipment/{eq.Id}", eq);

        }
    }
}