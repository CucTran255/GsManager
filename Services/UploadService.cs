using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using GsHoangAnh.Api;
using GsHoangAnh.Api.Data;
using GsHoangAnh.Api.Lib;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using GsHoangAnh.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace GsHoangAnh.Api.Services
{
    public class UploadService
    {
        string storageFolder = "default";
        string rootPath = "wwwroot/";

        UploadImageConfig uploadConfig;

        ApplicationDbContext db;
        IHttpContextAccessor httpContextAccessor;

        public UploadService(
            IHostingEnvironment env, ApplicationDbContext db,
            IHttpContextAccessor httpContextAccessor, IOptionsSnapshot<AppSettings> appSettings, MultiSiteAccessor multisiteAccessor)
        {
            this.storageFolder = multisiteAccessor.GetStorageFolder().ToLower();
            this.rootPath = string.IsNullOrWhiteSpace(env.WebRootPath) ? "" : env.WebRootPath.Replace("\\", "/").TrimEnd('/');
            this.uploadConfig = appSettings.Value.UploadImageConfig ?? new UploadImageConfig();
            this.db = db;
            this.httpContextAccessor = httpContextAccessor;
        }

        public string GetUrl(string path)
        {
            return httpContextAccessor.HttpContext.Request.GetHomeUrl(path);
        }

        public string GetUrl(Attachment at)
        {
            if (at != null)
            {
                return GetUrl(at.Url);
            }

            return null;
        }

        public string GetFullPath(string basepath)
        {
            return rootPath + basepath;
        }

        public string GetBasePath(string path)
        {
            if (path == "no")
            {
                return "";
            }
            path = path?.Replace("//", "/")?.Trim('/');
            //edit 2022.02.25   (http://203.162.251.204/fhs_covid/NightReceive_photo/) (SV203: C:\inetpub\FHS_Nigh)
            //return "/inetpub/FHS_Night/" + storageFolder + "/" + path + (System.IO.Path.HasExtension (path) ? "" : "/");
            return "/" + path + (System.IO.Path.HasExtension(path) ? "" : "/");

            //edit giống với thư mục ở server (ngày: 2019.11.21): gốc ở return comment
            //return "/inetpub/wwwroot/photos/" + storageFolder + "/" + path + (System.IO.Path.HasExtension (path) ? "" : "/");

            //return "/uploads/" + storageFolder + "/" + path + (System.IO.Path.HasExtension (path) ? "" : "/");
        }

        public async Task<Tuple<int, List<Attachment>>> GetAttachmentsAsync(string path, string accept, int offset = 0, int pagesize = 100)
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                path = "%" + GetBasePath(path) + "%";

                var query = db.Attachments.Where(t => t.Url.Contains(path)); //.Where (item => EF.Functions.ILike (item.Url, path));

                if (!string.IsNullOrWhiteSpace(accept))
                {
                    var filters = accept.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(item => item.Trim());

                    if (!filters.Any(item => item == "*"))
                    {
                        foreach (var filter in filters)
                        {
                            if (filter.Contains("/"))
                            {
                                var ss = filter.Replace("*", "");
                                query = query.Where(item => item.Type.Contains(ss));
                            }
                            else
                            {
                                var ss = filter.Replace(".", "").ToLower();
                                query = query.Where(item => item.Extension == ss);
                            }
                        }
                    }
                }

                var total = query.Count();

                query = query.OrderByDescending(item => item.CreateDate).Skip(offset).Take(pagesize);

                var list = await query.ToListAsync();

                return Tuple.Create(total, list);
            }
            return null;
        }

        public async Task<Attachment> UploadFileAsync(UploadBody body, string root = "")
        {
            if (body != null && body.File != null)
            {
                if (string.IsNullOrWhiteSpace(root))
                {
                    root = string.IsNullOrWhiteSpace(rootPath) ? "/wwwroot/" : rootPath;
                }
                string basePath = GetBasePath(body.Path);

                string fullPath = root + basePath;// @"C:\inetpub\FHS_Night\" + basePath; //GetFullPath(basePath);

                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                }

                if (body.File.Length > 0)
                {
                    var ext = Path.GetExtension(body.File.FileName).ToLower();
                    var title = string.IsNullOrWhiteSpace(body.ChangeNameTo) ?
                        Path.GetFileNameWithoutExtension(body.File.FileName) : body.ChangeNameTo;

                    var filename = title.Sanitize() + ext;
                    var url = basePath + filename;

                    var fullname = root + url;
                    var i = 1;

                    while (!body.Overwrite && System.IO.File.Exists(fullname))
                    {
                        url = basePath + filename.Replace(ext, "_" + ++i + ext);
                        fullname = root + url;
                    }

                    string thumbnail = null;

                    if (GsMedia.IsType(body.File.FileName, GsMediaType.Image) && ext != ".gif")
                    {
                        using (var image = new GsImage(body.File.OpenReadStream()))
                        {
                            // nếu thiết lập kích thước ảnh
                            if (body.ImageWidth.HasValue && body.ImageHeight.HasValue)
                            {
                                image.Resize(body.ImageWidth.Value, body.ImageHeight.Value, body.ResizeMode)
                                    .Save(fullname, body.ImageQuality);
                            }
                            // nếu không thiết lập kích thước và có tùy chọn optimize
                            else if (body.Optimize)
                            {
                                if (image.Width > uploadConfig.MaxImageWidth)
                                {
                                    image.ResizeWidth(uploadConfig.MaxImageWidth).Save(fullname, body.ImageQuality);
                                }
                                else if (image.Height > uploadConfig.MaxImageHeight)
                                {
                                    image.ResizeHeight(uploadConfig.MaxImageWidth).Save(fullname, body.ImageQuality);
                                }
                                else
                                {
                                    image.Save(fullname, body.ImageQuality);
                                }
                            }
                            else
                            {
                                image.Save(fullname, body.ImageQuality);
                            }

                            //nếu tạo thumbnail
                            if (body.CreateThumbnail)
                            {
                                int thumbw = body.ThumbnailWidth ?? uploadConfig.DefaultThumbnailWidth;
                                int thumbh = body.ThumbnailHeight ?? uploadConfig.DefaultThumbnailHeight;
                                string thumbsufix = string.Format("_{0}x{1}", thumbw, thumbh);

                                thumbnail = url.Replace(ext, thumbsufix + ext);
                                var thumbnailFile = fullname.Replace(ext, thumbsufix + ext);

                                image.Resize(thumbw, thumbh).Save(thumbnailFile, uploadConfig.DefaultThumbnailQuality);
                            }
                        }

                    }
                    else
                    {
                        using (var fileStream = new FileStream(fullname, FileMode.OpenOrCreate))
                        {
                            await body.File.CopyToAsync(fileStream);
                        }
                    }

                    var at = new Attachment
                    {
                        Title = title,
                        Size = body.File.Length,
                        Thumbnail = thumbnail,
                        Url = url,
                        //UrlRoot = urlRoot,
                        Type = body.File.ContentType,
                        Extension = ext.Trim('.'),
                        CreateDate = DateTime.Now
                    };

                    if (body.InsertDb)
                    {
                        db.Attachments.Add(at);

                        await db.SaveChangesAsync();
                    }

                    return at;
                }
            }

            return null;
        }

        public async Task<Attachment> SaveFileFromUrl(SaveImageUrlBody body)
        {
            if (string.IsNullOrWhiteSpace(body.ChangeNameTo))
            {
                return null;
            }
            Uri uri = new Uri(body.UrlDownload);

            string fname = System.IO.Path.GetFileName(uri.LocalPath);

            string basePath = GetBasePath(body.Path);
            string fullPath = GetFullPath(basePath);

            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
            }

            WebClient webClient = new WebClient();
            var stream = webClient.OpenRead(uri);
            var contentType = webClient.ResponseHeaders["Content-Type"];

            var ext = MimeTypeMap.GetExtension(contentType);
            var title = body.ChangeNameTo;

            var filename = title.Sanitize() + ext;
            var url = basePath + filename;

            var fullname = rootPath + url;
            var i = 1;

            while (!body.Overwrite && System.IO.File.Exists(fullname))
            {
                url = basePath + filename.Replace(ext, "_" + ++i + ext);
                fullname = rootPath + url;
            }

            string thumbnail = null;

            if (GsMedia.IsType(filename, GsMediaType.Image) && ext != ".gif")
            {
                using (var image = new GsImage(stream))
                {
                    // nếu thiết lập kích thước ảnh
                    if (body.ImageWidth.HasValue && body.ImageHeight.HasValue)
                    {
                        image.Resize(body.ImageWidth.Value, body.ImageHeight.Value, body.ResizeMode)
                            .Save(fullname, body.ImageQuality);
                    }
                    // nếu không thiết lập kích thước và có tùy chọn optimize
                    else if (body.Optimize)
                    {
                        if (image.Width > uploadConfig.MaxImageWidth)
                        {
                            image.ResizeWidth(uploadConfig.MaxImageWidth).Save(fullname, body.ImageQuality);
                        }
                        else if (image.Height > uploadConfig.MaxImageHeight)
                        {
                            image.ResizeHeight(uploadConfig.MaxImageWidth).Save(fullname, body.ImageQuality);
                        }
                        else
                        {
                            image.Save(fullname, body.ImageQuality);
                        }
                    }
                    else
                    {
                        image.Save(fullname, body.ImageQuality);
                    }

                    //nếu tạo thumbnail
                    if (body.CreateThumbnail)
                    {
                        int thumbw = body.ThumbnailWidth ?? uploadConfig.DefaultThumbnailWidth;
                        int thumbh = body.ThumbnailHeight ?? uploadConfig.DefaultThumbnailHeight;
                        string thumbsufix = string.Format("_{0}x{1}", thumbw, thumbh);

                        thumbnail = url.Replace(ext, thumbsufix + ext);
                        var thumbnailFile = fullname.Replace(ext, thumbsufix + ext);

                        image.Resize(thumbw, thumbh).Save(thumbnailFile, uploadConfig.DefaultThumbnailQuality);
                    }
                }

            }
            else
            {
                webClient.DownloadFile(uri, fullname);
            }

            var at = new Attachment
            {
                Title = title,
                Size = Convert.ToInt64(webClient.ResponseHeaders["Content-Length"]),
                Thumbnail = thumbnail,
                Url = url,
                Type = contentType,
                Extension = ext.Trim('.'),
                CreateDate = DateTime.Now
            };

            if (body.InsertDb)
            {
                db.Attachments.Add(at);

                await db.SaveChangesAsync();
            }

            return at;

        }

        // public void DeleteFile(string fullname)
        // {
        //     if (System.IO.File.Exists(fullname))
        //     {
        //         try
        //         {
        //             System.IO.File.Delete(fullname);
        //         }
        //         catch { }
        //     }
        // }


        public void DeleteFile(string fullname)
        {
            if (!fullname.Contains("wwwroot"))
            {
                fullname = "wwwroot/" + fullname;
            }
            string startupPath = System.IO.Directory.GetCurrentDirectory();
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), string.Format("wwwroot/logs/check-data.txt"));
            System.IO.FileInfo file = new System.IO.FileInfo(path);
            if (!file.Exists)
            {
                using (FileStream fs = System.IO.File.Create(path))
                {
                    fs.Close();
                }
            }
            //System.IO.File.WriteAllText(path, String.Empty);
            using (StreamWriter w = System.IO.File.AppendText(path)) // Không xóa nội dung hiện có
            {
                w.WriteLine("0: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                w.WriteLine("1: " + fullname);
                if (System.IO.File.Exists(fullname))
                {
                    try
                    {
                        System.IO.File.Delete(fullname);
                        w.WriteLine("2");
                    }
                    catch (Exception e)
                    {
                        w.WriteLine("3: " + e.Message);
                    }
                }
                w.Close();
            }


        }



        public void DeleteFileByUrl(string url, string root = "")
        {
            root = string.IsNullOrWhiteSpace(root) ? root : rootPath;
            DeleteFile(root + url);
        }
        public async Task DeleteFileByUrlRange(List<string> urls, string root = "")
        {
            root = string.IsNullOrWhiteSpace(root) ? rootPath : root;

            // Danh sách chứa các tác vụ xóa file
            var deleteTasks = new List<Task>();

            foreach (var url in urls)
            {
                string fullPath = root + url;

                // Sử dụng Task.Run để gọi phương thức xóa file bất đồng bộ
                deleteTasks.Add(Task.Run(() => DeleteFileUrl(fullPath)));
            }

            // Chờ tất cả các tác vụ hoàn tất
            await Task.WhenAll(deleteTasks);
        }

        public void DeleteFileUrl(string fullname)
        {
            if (!fullname.Contains("wwwroot"))
            {
                fullname = "wwwroot/" + fullname;
            }
            if (System.IO.File.Exists(fullname))
            {
                try
                {
                    System.IO.File.Delete(fullname);
                }
                catch
                {
                }
            }

        }


    }
}