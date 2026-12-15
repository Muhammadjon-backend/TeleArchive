using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TeleArchiveNative
{
    internal static class ApplicationIcon
    {
        private static readonly ImageSource _image = Load();

        public static ImageSource Image
        {
            get { return _image; }
        }

        private static ImageSource Load()
        {
            using (Stream stream = typeof(ApplicationIcon).Assembly.GetManifestResourceStream("TeleArchive.ApplicationIcon"))
            {
                if (stream == null) throw new InvalidOperationException("The embedded TeleArchive icon was not found.");
                BitmapFrame frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                frame.Freeze();
                return frame;
            }
        }
    }
}
