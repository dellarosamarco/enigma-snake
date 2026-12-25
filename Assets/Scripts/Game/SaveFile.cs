using System;
using System.IO;
using EnigmaSnake.Core;
using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>Writes the progress safely: the previous copy is kept until the new one is complete.</summary>
    public static class SaveFile
    {
        private static string MainPath { get { return Path.Combine(Application.persistentDataPath, "progress.txt"); } }
        private static string BackupPath { get { return MainPath + ".bak"; } }

        public static Progress Read()
        {
            return ReadOne(MainPath) ?? ReadOne(BackupPath) ?? new Progress();
        }

        private static Progress ReadOne(string path)
        {
            try { return File.Exists(path) ? Progress.Load(File.ReadAllText(path)) : null; }
            catch (Exception e)
            {
                Debug.LogWarning("Save not readable: " + e.Message);
                return null;
            }
        }

        public static void Write(Progress p)
        {
            try
            {
                string temp = MainPath + ".tmp";
                File.WriteAllText(temp, p.Save());
                // Only a complete file may become the backup.
                if (ReadOne(MainPath) != null) File.Copy(MainPath, BackupPath, true);
                if (File.Exists(MainPath)) File.Delete(MainPath);
                File.Move(temp, MainPath);
            }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }
    }
}
