using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Common;

namespace WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TestController : ControllerBase
    {
        [HttpGet("success")]
        public IActionResult GetSuccessTest()
        {
            var dummyData = new { Developer = "Dev 1", Project = "BusinessERP", Status = "Active" };
            var response = API_Response<object>.Success(dummyData, "Found data successfully.");
            return Ok(response);
        }
        
        [HttpGet("error")]
        public IActionResult GetErrorTest()
        {
            var errors = new List<string> { "Validation failed: File size too large.", "Unauthorized company access." };
            var response = API_Response<object>.Failure(errors, "One or more errors occurred.");
            return BadRequest(response);
        }
    }
}
