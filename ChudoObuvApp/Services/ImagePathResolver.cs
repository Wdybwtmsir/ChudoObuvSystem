using System.IO;

namespace ChudoObuvApp.Services
{
    public static class ImagePathResolver
    {
        public static string ResolveProductImagePath(string? imageFileName)
        {
            string assetsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets");
            string placeholderPath = Path.Combine(assetsDirectory, "picture.png");

            if (!string.IsNullOrWhiteSpace(imageFileName))
            {
                string sanitizedName = Path.GetFileName(imageFileName.Trim());
                string candidatePath = Path.Combine(assetsDirectory, "Images", sanitizedName);
                if (File.Exists(candidatePath))
                {
                    return candidatePath;
                }
            }

            if (File.Exists(placeholderPath))
            {
                return placeholderPath;
            }

            return "pack://application:,,,/ChudoObuvApp;component/Assets/picture.png";
        }
    }
}
