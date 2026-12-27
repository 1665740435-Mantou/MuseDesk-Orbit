// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace MuseDesk
{
    partial class Desk
    {
        const int PackSize = 320;
        const int MaxImageBytes = 12 * 1024 * 1024;
        const int MaxPackBytes = 128 * 1024 * 1024;
        const int MaxImages = 100;
        readonly string packPreference = Path.Combine(Browser.Home, "avatar-pack.txt");
        string packPath = "";
        bool loadingPack;
        string packMessage = "";
        sealed class PackItem
        {
            public string Name;
            public BitmapSource Photo;
        }

        Dictionary<string, PackItem> pack = new Dictionary<string, PackItem>(StringComparer.OrdinalIgnoreCase);
        static string MatchKey(string name)
        {
            string s = (name ?? "").Normalize(NormalizationForm.FormKC);
            return new string(s.Where(c => !Char.IsWhiteSpace(c) && c != '-' && c != '_').ToArray());
        }

        BitmapSource MatchPack(Profile p, int n)
        {
            PackItem item;
            string name = String.IsNullOrWhiteSpace(p.Name) ? "Account " + n.ToString("00") : p.Name;
            if (pack.TryGetValue(MatchKey(name), out item) || pack.TryGetValue(n.ToString("00"), out item) || pack.TryGetValue(n.ToString(), out item))
                return item.Photo;
            return null;
        }

        // ZIP entries are read as bounded byte streams. Entry names never become disk paths.
        sealed class PackReader
        {
            readonly Dictionary<string, PackItem> images = new Dictionary<string, PackItem>(StringComparer.OrdinalIgnoreCase);
            int remaining = MaxPackBytes;
            public int Skipped;
            static bool IsCandidate(string name)
            {
                string ext = Path.GetExtension(name).ToLowerInvariant();
                return !name.StartsWith(".") && (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp");
            }

            void AddFile(string name, long length, Func<Stream> open)
            {
                string stem = Path.GetFileNameWithoutExtension(name);
                string key = MatchKey(stem);
                if (length < 1 || length > MaxImageBytes || key == "" || images.ContainsKey(key))
                {
                    Skipped++;
                    return;
                }

                if (images.Count >= MaxImages || length > remaining)
                    throw new InvalidDataException("Use up to 100 images totaling 128 MB or less.");
                remaining -= (int)length;
                try
                {
                    byte[] data = new byte[(int)length];
                    using (Stream stream = open())
                    {
                        int position = 0;
                        while (position < data.Length)
                        {
                            int read = stream.Read(data, position, data.Length - position);
                            if (read <= 0)
                                throw new EndOfStreamException();
                            position += read;
                        }

                        if (stream.ReadByte() != -1)
                            throw new InvalidDataException();
                    }

                    images.Add(key, new PackItem { Name = stem, Photo = Decode(data, PackSize) });
                }
                catch (Exception)
                {
                    Skipped++;
                }
            }

            public Dictionary<string, PackItem> Read(string path)
            {
                if (String.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) ||
                    path.StartsWith(@"\\") || path.StartsWith("//") ||
                    new DriveInfo(Path.GetPathRoot(path)).DriveType == DriveType.Network)
                    throw new InvalidDataException("Choose a folder or ZIP on a local drive.");
                if (Directory.Exists(path))
                {
                    var files = new DirectoryInfo(path).EnumerateFiles().Where(f => (f.Attributes & FileAttributes.ReparsePoint) == 0 && IsCandidate(f.Name)).Take(1001).ToList();
                    if (files.Count > 1000)
                        throw new InvalidDataException("Choose a smaller folder.");
                    foreach (var f in files.OrderBy(f => f.Name, StringComparer.Ordinal))
                        AddFile(f.Name, f.Length, f.OpenRead);
                }
                else if (File.Exists(path) && path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    if (new FileInfo(path).Length > MaxPackBytes)
                        throw new InvalidDataException("Choose a ZIP up to 128 MB.");
                    using (var zip = ZipFile.OpenRead(path))
                    {
                        if (zip.Entries.Count > 1000)
                            throw new InvalidDataException("Choose a ZIP with fewer entries.");
                        foreach (var entry in zip.Entries.OrderBy(e => e.FullName, StringComparer.Ordinal))
                        {
                            string full = entry.FullName.Replace('\\', '/');
                            string leaf = full.Substring(full.LastIndexOf('/') + 1);
                            if (leaf.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !IsCandidate(leaf) ||
                                full.StartsWith("/") || full.Split('/').Any(s => s == ".." || s == "__MACOSX"))
                                continue;
                            AddFile(leaf, entry.Length, entry.Open);
                        }
                    }
                }
                else
                    throw new InvalidDataException("Choose an existing folder or .zip file.");
                if (images.Count == 0)
                    throw new InvalidDataException("No readable images found. Try PNG, JPG or BMP files up to 12 MB each.");
                return images;
            }
        }

        void RefreshPack()
        {
            Array.Clear(avatarCache, 0, avatarCache.Length);
            for (int n = 1; n <= Total; n++)
            {
                if (tiles[n] != null)
                    DrawPortrait(n);
                InvalidateCaption(n);
            }
        }

        async Task RestorePack()
        {
            try
            {
                if (!File.Exists(packPreference))
                    return;
                packPath = File.ReadAllText(packPreference).Trim();
                if (!await UsePack(packPath, false) && !finished)
                    Notify("Avatar pack unavailable. Open Avatar pack to reconnect.");
            }
            catch (IOException)
            {
                Notify("Could not read the saved avatar pack location.");
            }
            catch (UnauthorizedAccessException)
            {
                Notify("The avatar pack location is inaccessible.");
            }
        }

        async Task<bool> UsePack(string path, bool remember = true)
        {
            if (loadingPack)
                return false;
            loadingPack = true;
            packMessage = "";
            try
            {
                var loader = new PackReader();
                var next = await Task.Run(() => loader.Read(path));
                if (finished)
                    return false;
                if (remember)
                {
                    Directory.CreateDirectory(Browser.Home);
                    string temp = packPreference + ".tmp";
                    File.WriteAllText(temp, path);
                    if (File.Exists(packPreference))
                        File.Replace(temp, packPreference, null);
                    else
                        File.Move(temp, packPreference);
                }

                packPath = path;
                pack = next;
                RefreshPack();
                if (loader.Skipped != 0)
                    packMessage = "Unreadable, oversized or duplicate files skipped: " + loader.Skipped;
                return true;
            }
            catch (InvalidDataException ex)
            {
                packMessage = ex.Message;
            }
            catch (Exception)
            {
                packMessage = "Could not load this pack. Check the location and file permissions.";
            }
            finally
            {
                loadingPack = false;
            }

            return false;
        }

        void ForgetPack()
        {
            if (loadingPack)
                return;
            try
            {
                if (File.Exists(packPreference))
                    File.Delete(packPreference);
                packPath = packMessage = "";
                pack.Clear();
                RefreshPack();
            }
            catch (Exception)
            {
                packMessage = "Could not remove the saved location. Check file permissions.";
            }
        }

        void FollowPack(int n)
        {
            if (Change(n, p =>
            {
                p.Image = "";
                p.Plain = false;
            }))
            {
                Dismiss();
                Notify("Automatic avatar matching enabled");
            }
        }
    }
}
