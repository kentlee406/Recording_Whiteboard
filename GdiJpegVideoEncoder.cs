using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using SharpAvi;
using SharpAvi.Codecs;

namespace Recording_Whiteboard
{
    /// <summary>
    /// Fast JPEG encoder using GDI+ (System.Drawing) instead of the slow WPF-based
    /// MotionJpegVideoEncoderWpf. No STA requirement. Accepts top-down BGRA32 input.
    /// </summary>
    public class GdiJpegVideoEncoder : IVideoEncoder
    {
        private readonly int _width, _height, _quality;

        private static readonly ImageCodecInfo JpegCodec =
            ImageCodecInfo.GetImageEncoders().First(e => e.FormatID == ImageFormat.Jpeg.Guid);

        public GdiJpegVideoEncoder(int width, int height, int quality = 70)
        {
            _width   = width;
            _height  = height;
            _quality = quality;
        }

        public FourCC        Codec          => KnownFourCCs.Codecs.MotionJpeg;
        public BitsPerPixel  BitsPerPixel   => BitsPerPixel.Bpp32;
        // Upper bound for one JPEG frame; GDI+ JPEG is always smaller than raw pixels
        public int           MaxEncodedSize => _width * _height * 3;

        public int EncodeFrame(byte[] source, int srcOffset,
                               byte[] destination, int destOffset,
                               out bool isKeyFrame)
        {
            isKeyFrame = true;
            int stride = _width * 4; // 32bpp = 4 bytes per pixel, top-down

            var gch = GCHandle.Alloc(source, GCHandleType.Pinned);
            try
            {
                var ptr = IntPtr.Add(gch.AddrOfPinnedObject(), srcOffset);
                // Create a Bitmap view over the source bytes (no copy)
                using var bmp = new Bitmap(_width, _height, stride,
                                           PixelFormat.Format32bppArgb, ptr);

                var encParams = new EncoderParameters(1);
                encParams.Param[0] = new EncoderParameter(Encoder.Quality, (long)_quality);

                using var ms = new MemoryStream(destination.Length);
                bmp.Save(ms, JpegCodec, encParams);

                int len = (int)ms.Length;
                Buffer.BlockCopy(ms.GetBuffer(), 0, destination, destOffset, len);
                return len;
            }
            finally
            {
                gch.Free();
            }
        }
    }
}
