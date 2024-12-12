using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GsHoangAnh.Api
{
    [Produces("application/json")]
    [Route("api/options")]
    public class OptionsController : BaseController
    {
        //[GsAuthorize(Caps = "Option.Manage")]
        public ActionResult NonAction()
        {
            return null;
        }

        [HttpGet]
        //[AllowAnonymous]
        public IActionResult GetList()
        {
            //loại sms api key và mailchimp api key
            var list = options.Items.ToDictionary(item => item.Key, item => item.Value);

            return Ok(list);
        }

        [HttpPost]
        public IActionResult SetOption([FromBody] Dictionary<string, object> listOptions)
        {
            if (listOptions != null)
            {
                List<string> excluded = new List<string>(new string[] {
                    "AppId",
                    "IsConnected",
                });

                foreach (var option in listOptions)
                {
                    if (!excluded.Contains(option.Key))
                    {
                        options.SetOption(option.Key, option.Value);
                    }
                }
            }

            return Success();
        }

        [HttpPost("{name}")]
        public IActionResult SetOption(string name, [FromBody] dynamic value)
        {
            options.SetOption(name, value);

            return Success();
        }

        //set giá trị null cho một trường.
        [HttpPost("setNull/{name}")]
        public IActionResult SetOptionNull(string name)
        {
            var found = db.Options.Where(item => item.Name.ToLower() == name.ToLower()).FirstOrDefault();

            if (found != null)
            {
                found.Value = null;
                db.SaveChanges();
            }

            return Success();
        }

        [HttpDelete("{name}")]
        public IActionResult RemoveOption(string name)
        {
            options.RemoveOption(name);

            return Success();
        }

    }
}