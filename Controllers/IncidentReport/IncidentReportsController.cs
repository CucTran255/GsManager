// using System;
// using System.Collections.Generic;
// using System.Linq;
// using System.Threading.Tasks;
// using Microsoft.AspNetCore.Http;
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.EntityFrameworkCore;
// using GsHoangAnh.Api.Data;
// using GsHoangAnh.Api.Models;
// using System.IO;
// using System.Data;
// using GsHoangAnh.Api.Services;
// using GsHoangAnh.Api.RequestBody;

// namespace GsHoangAnh.Api
// {
//     [Produces("application/json")]
//     [Route("api/[controller]")]
//     //[ApiController]
//     public class IncidentReportsController : BaseController
//     {
//         [HttpGet]
//         public async Task<IActionResult> GetList(int page = 1, int pageSize = 60, string search = "")
//         {
//             try
//             {
//                 //var admin = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 5);
//                 //var adminDepart = CurrentUser.Roles.Any(t => t.RoleId == 1 || t.RoleId == 6 || t.RoleId == 7);

//                 var query = db.IncidentReports.Where(t =>
//                 (string.IsNullOrWhiteSpace(search) || t.Code.Contains(search)
//                 || t.Priority.Contains(search) || t.UrgencyLevel.Contains(search)
//                 || t.IssueCate.Contains(search)
//                 || t.ImpactScope.Contains(search)
//                 || t.SourceOfIssue.Contains(search)
//                 || t.HandlingStatus.Contains(search))).AsNoTracking();

//                 //#Total
//                 var total = await query.CountAsync();

//                 query = query.OrderBy(t => t.Code);
//                 //#Size
//                 query = query.Skip((page - 1) * pageSize).Take(pageSize);
//                 var list = await FormatIncidentReport(query).ToListAsync();

//                 if (page > 1 && list.Count == 0)
//                 {
//                     return await GetList(page - 1, pageSize, search);
//                 }
//                 return Ok(
//                     new
//                     {
//                         total = total,
//                         items = list,
//                     }
//                 );
//             }
//             catch (Exception ex)
//             {
//                 return Error(new
//                 {
//                     error = true,
//                     message = ex.Message,
//                     ex = ex
//                 });
//             }
//         }

//         [HttpGet("{code}")]
//         public async Task<IActionResult> Detail(string code)
//         {
//             try
//             {
//                 var query = db.IncidentReports.Where(t => t.Code == code).AsNoTracking();
//                 if (query.Any())
//                 {
//                     return Ok((await FormatIncidentReport(query).ToListAsync()).FirstOrDefault());
//                 }
//                 return Error("Not found");
//             }
//             catch (Exception ex)
//             {
//                 return Error(new
//                 {
//                     Message = ex.Message,
//                     Detail = ex
//                 });
//             }
//         }

//         [HttpPost]
//         public async Task<IActionResult> Create([FromBody] IncidentReport model)
//         {
//             try
//             {
//                 var found = db.IncidentReports.FirstOrDefault(t => t.Code == model.Code);
//                 if (found!=null)
//                 {
//                     return Error(new
//                     {
//                         error = true,
//                         field = "Code",
//                         message = "Đã tồn tại"
//                     });
//                 }

//                 //throw new Exception();
//                 db.IncidentReports.Add(new IncidentReport
//                 {
//                     Code = model.Code,
//                     Priority = model.Priority,
//                     UrgencyLevel = model.UrgencyLevel,
//                     IssueCate = model.IssueCate,
//                     ImpactScope = model.ImpactScope,
//                     SourceOfIssue = model.SourceOfIssue,
//                     HandlingStatus = model.HandlingStatus

//                 });
//                 await db.SaveChangesAsync();
//                 return Success();
//             }
//             catch (Exception ex)
//             {
//                 return Error(new
//                 {
//                     Message = ex.Message,
//                     Detail = ex
//                 });
//             }
//         }

//         //
//         [HttpPut("{code}")]
//         public async Task<IActionResult> Update(string code, [FromBody] IncidentReport model)
//         {
//             try
//             {
//                 var found = db.IncidentReports.FirstOrDefault(t => t.Code == code);

//                 if (found != null)
//                 {
//                     //found.Code = model.Code;
//                     found.Code = model.Code;
//                     found.Priority = model.Priority;
//                     found.UrgencyLevel = model.UrgencyLevel;
//                     found.IssueCate = model.IssueCate;
//                     found.ImpactScope = model.ImpactScope;
//                     found.SourceOfIssue = model.SourceOfIssue;
//                     found.HandlingStatus = model.HandlingStatus;
//                     await db.SaveChangesAsync();
//                     return Success();
//                 }
//                 else
//                 {
//                     return Error("Not found!");
//                 }
//             }
//             catch (Exception ex)
//             {
//                 return Error(new
//                 {
//                     Message = ex.Message,
//                     Detail = ex
//                 });
//             }
//         }

//         [HttpDelete("{code}")]
//         public async Task<IActionResult> Delete(string code)
//         {
//             try
//             {
//                 var found = db.IncidentReports.Where(t => t.Code == code).FirstOrDefault();
//                 if (found != null)
//                 {
//                     db.IncidentReports.Remove(found);
//                     await db.SaveChangesAsync();
//                     return Success();
//                 }
//                 return Error("Not found!");
//             }
//             catch (Exception ex)
//             {
//                 return Error(new
//                 {
//                     Message = ex.Message,
//                     Detail = ex
//                 });
//             }
//         }

//     }
// }