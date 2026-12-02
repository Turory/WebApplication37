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
                .FirstOrDefault(x => x.Id == id);

            if (res == null)
                return NotFound();
            return Ok(res);
        }

        [HttpGet("available")]
        public IActionResult AvailableEqs(bool rent = false)
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.IsRented == rent);

            if (res == null)
                return NotFound();
            return Ok(res);
        }

        [HttpGet("rented")]
        public IActionResult RentedEqs(bool rent = true)
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.IsRented == rent);

            if (res == null)
                return NotFound();
            return Ok(res);
        }

        [HttpGet("search")]
        public IActionResult SearchByCategory([FromQuery] string category)
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

            if (res == null)
                return Ok();
            return Ok(res);
        }

        [HttpGet("filter")]
        public IActionResult SearchByMPrice([FromQuery] int maxPrice)
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.PricePerDay <= maxPrice);

            if (res == null)
                return Ok();
            return Ok(res);
        }

        [HttpPost]
        public IActionResult regEq([FromBody] Equipment eq)
        {
            var eqs = EquipmentStorage.Load();

            if (string.IsNullOrWhiteSpace(eq.Title) ||
                string.IsNullOrWhiteSpace(eq.Category) ||
                string.IsNullOrWhiteSpace(eq.SerialNumber) ||
                eq.PricePerDay <= 0)
                return BadRequest();

            if (eqs.Any(x => x.SerialNumber == eq.SerialNumber))
                return Conflict();

            eq.Id = eqs.Count == 0 ? 1 : eqs.Max(x => x.Id) + 1;
            eq.IsRented = false;
            eq.Renter = "";
            eq.RentalDays = 0;
            eqs.Add(eq);
            EquipmentStorage.Save(eqs);

            return Created($"/api/equipment/{eq.Id}", eq);
        }

        [HttpPut("{id}")]
        public IActionResult ChangeEq(int id, [FromBody] Equipment updated)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x => x.Id == id);

            if (eq == null)
                return NotFound();
            if (eq.IsRented == true)
                return Conflict();

            if (string.IsNullOrWhiteSpace(updated.Title) ||
                string.IsNullOrWhiteSpace(updated.Category) ||
                string.IsNullOrWhiteSpace(updated.SerialNumber) ||
                updated.PricePerDay <= 0)
                return BadRequest();

            eq.Title = updated.Title;
            eq.Category = updated.Category;
            eq.SerialNumber = updated.SerialNumber;
            eq.PricePerDay = updated.PricePerDay;

            EquipmentStorage.Save(eqs);
            return Ok(eq);
        }

        [HttpDelete("{id:int}")]
        public IActionResult DeleteEq(int id)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x => x.Id == id);

            if (eq == null)
                return NotFound();
            if (eq.IsRented == true)
                return Conflict();

            eqs.Remove(eq);
            EquipmentStorage.Save(eqs);
            return NoContent();
        }

        //------

        [HttpPost("{id}/rent")]
        public IActionResult RentEq(int id, [FromBody] RentRequest rentReq)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x => x.Id == id);

            if (eq == null)
                return NotFound();
            if (eq.IsRented == true)
                return Conflict();

            if (string.IsNullOrEmpty(rentReq.Renter) ||
                0 > rentReq.Days || rentReq.Days > 31)
                return BadRequest();

            eq.Renter = rentReq.Renter;
            eq.RentalDays = rentReq.Days;
            eq.IsRented = true;
            EquipmentStorage.Save(eqs);

            return Ok(new
            {
                title = eq.Title,
                renter = eq.Renter,
                rentalDays = eq.RentalDays,
                cost = eq.PricePerDay * eq.RentalDays,
            });
        }

        [HttpPost("{id}/return")]
        public IActionResult ReturnEq(int id)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x => x.Id == id);

            if (eq == null)
                return NotFound();
            if (eq.IsRented == false)
                return Conflict();

            eq.IsRented = false;
            eq.Renter = string.Empty;
            eq.RentalDays = 0;
            EquipmentStorage.Save(eqs);

            return Ok("вОЗВРАЩЕНО");
        }

        [HttpGet("statistics")]
        public IActionResult GetStats()
        {
            var eqs = EquipmentStorage.Load();

            int Count = eqs.Count();

            int CountFree = eqs.Count(x => x.IsRented == false);
            int CountRented = eqs.Count(x => x.IsRented == true);

            decimal AvrPrice = eqs.Average(x => x.PricePerDay);

            string? Name = eqs
                .Where(x => x.IsRented == false)
                .MaxBy(x => x.PricePerDay)?
                .Title;

            decimal All = eqs
                .Where(x => x.IsRented == true)
                .Sum(x => x.PricePerDay * x.RentalDays);

            return Ok(new
            {
                allEqs = Count,
                freeEqs = CountFree,
                rentedEqs = CountRented,
                averagePrice = AvrPrice,
                FreeAndExpensive = Name,
                AllPrice = All,
            });
        }

    }
}