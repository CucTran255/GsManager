using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using GsHoangAnh.Api.RequestBody;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GsHoangAnh.Api {
    [Produces ("application/json")]
    [Route ("api/attachments")]
    public class AttachmentsController : BaseController {
        [HttpGet]
        public async Task<IActionResult> GetList (string path, string accept = null, int offset = 0, int pagesize = 100) {
            var result = await uploadService.GetAttachmentsAsync (path, accept, offset, pagesize);
            if (result != null) {
                return Ok (new {
                    total = result.Item1,
                        items = result.Item2
                });

            }
            return Error ("Chưa chỉ định thư mục.");
        }

        [HttpPost]
        public async Task<IActionResult> Upload (UploadBody body) {
            try {
                var at =await uploadService.UploadFileAsync (body);
                return Ok (at);
            } catch (Exception ex) {
                return Error (ex.Message);
            }
            //var at = await uploadService.UploadFileAsync (body);

            return Error ("Upload file lỗi");
        }

        [HttpGet ("{id}")]
        public async Task<IActionResult> Download (int id) {
            var found = await db.Attachments.FindAsync (id);
            if (found != null) {
                if (System.IO.File.Exists (environment.WebRootPath + found.Url)) {
                    var str = System.IO.File.OpenRead (environment.WebRootPath + found.Url);
                    Response.Headers["Content-Disposition"] = string.Format ("attachment; filename=\"{0}.{1}\"", found.Title, found.Extension);
                    return File (str, found.Type);
                }
                return NotFound (new { error = "Không tìm thấy file" });
            }
            return NotFound (new { error = "Không tìm thấy file" });
        }

        [HttpDelete ("{id}")]
        public async Task<IActionResult> Delete (int id) {
            var found = await db.Attachments.FindAsync (id);
            if (found != null) {
                uploadService.DeleteFileByUrl (found.Url);
                db.Attachments.Remove (found);
                await db.SaveChangesAsync ();

                return Success ();
            }
            return NotFound (new { error = "File is not found" });
        }

        [HttpDelete]
        public IActionResult DeleteByUrl (string url) {
            if (!string.IsNullOrWhiteSpace (url)) {
                uploadService.DeleteFileByUrl (url);
                return Success ();
            }
            return Error ("Tham số url không được null");
        }
    }

}