using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
//using SixLabors.ImageSharp.Processing.Overlays;
//using SixLabors.ImageSharp.Processing.Transforms;
using SixLabors.Primitives;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api
{
    public class GsImage : IDisposable
    {
        private Image<Rgba32> _image;
        private IImageFormat _imageFormat;

        public GsImage(Image<Rgba32> image)
        {
            _image = image;
            _image.Mutate(x => x.AutoOrient());
            _imageFormat = JpegFormat.Instance;
        }

        public GsImage(Stream imageFileStream)
        {
            _image = Image.Load<Rgba32>(imageFileStream, out _imageFormat);
            _image.Mutate(x => x.AutoOrient());
        }

        public int Width
        {
            get
            {
                return _image.Width;
            }
        }

        public int Height
        {
            get
            {
                return _image.Height;
            }
        }

        public GsImage BackgroundColor(Rgba32 color)
        {
            _image.Mutate(x => x.BackgroundColor(color));

            return this;
        }

        public GsImage Crop(int width, int height, int x = 0, int y = 0)
        {
            if (x < 0 || x > Width) x = 0;
            if (y < 0 || y > Height) y = 0;
            if (width > Width) width = Width;
            if (height > Height) height = Height;

            //TODO:20210616
            //_image.Mutate(op => op.Crop(new Rectangle(x, y, width, height)));

            return this;
        }

        public GsImage ResizeWidth(int width)
        {
            int height = this.Height * width / this.Width;
            Resize(width, height, GsImageResizeMode.Max);

            return this;
        }

        public GsImage ResizeHeight(int height)
        {
            int width = this.Width * height / this.Height;
            Resize(width, height, GsImageResizeMode.Max);

            return this;
        }

        public GsImage Resize(int width, int height)
        {
            Resize(width, height, GsImageResizeMode.Cover);

            return this;
        }

        public GsImage Resize(int width, int height, GsImageResizeMode mode)
        {
            ResizeMode rmode = ResizeMode.Crop;

            if (mode == GsImageResizeMode.Contain) rmode = ResizeMode.Pad;
            if (mode == GsImageResizeMode.Stretch) rmode = ResizeMode.Stretch;
            if (mode == GsImageResizeMode.Max) rmode = ResizeMode.Max;

            _image.Mutate(op => op.Resize(new ResizeOptions
            {
                Mode = rmode,
                Position = AnchorPositionMode.Center,
                Size = new SixLabors.ImageSharp.Size(width, height), //TODO: 20200616
                Compand = false
            }));

            return this;
        }

        public GsImage Optimize(GsImageSize size)
        {
            var width = this.Width;
            switch (size)
            {
                case GsImageSize.SD:
                    if (this.Width > 720)
                    {
                        ResizeWidth(720);
                    }
                    if (this.Height > 480)
                    {
                        ResizeHeight(480);
                    }
                    break;
                case GsImageSize.DH:
                    if (this.Width > 1280)
                    {
                        ResizeWidth(1280);
                    }
                    if (this.Height > 720)
                    {
                        ResizeHeight(720);
                    }
                    break;
                case GsImageSize.FDH:
                    if (this.Width > 1920)
                    {
                        ResizeWidth(1920);
                    }
                    if (this.Height > 1080)
                    {
                        ResizeHeight(1080);
                    }
                    break;
                case GsImageSize.UHD:
                    if (this.Width > 3840)
                    {
                        ResizeWidth(3840);
                    }
                    if (this.Height > 2160)
                    {
                        ResizeHeight(2160);
                    }
                    break;
            }

            return this;
        }

        public GsImage Save(string fullname)
        {
            _image.Save(fullname);

            return this;
        }

        public GsImage Save(string fullname, int? quality)
        {
            if (quality.HasValue && _imageFormat.Name == JpegFormat.Instance.Name)
            {
                JpegEncoder encode = new JpegEncoder
                {
                    Quality = quality.Value
                };
                _image.Save(fullname, encode);
            }

            _image.Save(fullname);

            return this;
        }

        public GsImage Clone()
        {
            return new GsImage(_image.Clone<Rgba32>());
        }

        public void Dispose()
        {
            _image.Dispose();
            _image = null;
        }
    }

    // public class RsUploadImageConfig
    // {
    //     public RsUploadImageConfig()
    //     {
    //         this.DefaultImageQuality = 90;
    //         this.DefaultThumbnailQuality = 90;
    //         this.MaxImageHeight = 1080;
    //         this.MaxImageWidth = 1920;
    //         this.DefaultThumbnailWidth = 200;
    //         this.DefaultThumbnailHeight = 200;
    //     }
    //     public int DefaultImageQuality { get; set; }
    //     public int MaxImageWidth { get; set; }
    //     public int MaxImageHeight { get; set; }
    //     public int DefaultThumbnailQuality { get; set; }
    //     public int DefaultThumbnailWidth { get; set; }
    //     public int DefaultThumbnailHeight { get; set; }
    // }

    public enum GsImageSize
    {
        SD, //720x480
        DH, //1280x720
        FDH, // 1920x1080
        UHD // 3840x2160
    }

    public enum GsImageResizeMode
    {
        Contain,
        Cover,
        Stretch,
        Max
    }
}
