using Microsoft.AspNetCore.StaticFiles;
using System.IO;

namespace GsHoangAnh.Api
{
    public class GsMedia
    {
        public static string GetFilter(GsMediaType type)
        {
            switch (type)
            {
                case GsMediaType.Code: return ".cs|.cshtml|.php|.js|.jsx|.css|.html|.html|.json|.c|.h|.m|.a|.java";
                case GsMediaType.Image: return ".jpg|.gif|.png|.bmp|.jpeg";
                case GsMediaType.Video: return ".mp4|.avi|.wmv|.flv|.ogg|.mpg|.mpeg";
                case GsMediaType.Audio: return ".mp3|.aac|.ac3|.wma|.wav|.arc|.midi";
                case GsMediaType.Flash: return ".swf";
                case GsMediaType.Text: return ".txt|.rtf";
                case GsMediaType.Document: return ".doc|.docx|.ppt|.pptx|.odd|.odc|.odt|.svg|.sxd|.pdf|.prc|.epub|.txt|.ogg|.rtf";
                case GsMediaType.Presentations: return ".ppt|.pptx|.odp|.sda|.sdd|.sdp|.vor";
                case GsMediaType.Spreadsheet: return ".xls|.xlsx|.ods|.csv|.xlsm|.xlsb";
                case GsMediaType.Compressed: return ".rar|.zip|.cab|.arj|.lzh|.ace|.7zip|.tar|.gzip|.uue|.bz2|.jar|.z";
            }
            return "*";
        }

        public static bool IsType(string filename, GsMediaType type)
        {
            if (string.IsNullOrWhiteSpace(filename)) return false;
            string ext = Path.GetExtension(filename)?.ToLower();
            return string.IsNullOrWhiteSpace(ext) ? false : GetFilter(type).Contains(ext);
        }

        public static string GetMimeType(string filename)
        {
            string contentType;
            new FileExtensionContentTypeProvider().TryGetContentType(filename, out contentType);
            return contentType ?? "application/octet-stream";
        }

        public static string GetExtension(string filename)
        {
            return Path.GetExtension(filename)?.ToLower();
        }
    }

    public enum GsMediaType
    {
        Code,
        Image,
        Video,
        Audio,
        Text,
        Document,
        Spreadsheet,
        Presentations,
        Compressed,
        Flash,
        Other
    }
}