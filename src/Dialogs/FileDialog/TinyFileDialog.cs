using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Toolbox.Core;

namespace MapStudio.UI
{
    /// <summary>
    /// A native dialog that is about to be shown. Passed to <see cref="TinyFileDialog.Interceptor"/>.
    /// </summary>
    public class NativeDialogRequest
    {
        /// <summary>open, save, folder, info, error or yesno.</summary>
        public string Kind;
        public string Message;
        public string FileName;
        public List<string> Filters = new List<string>();
        public bool MultiSelect;
    }

    /// <summary>
    /// The answer to a native dialog, given in its place.
    /// </summary>
    public class NativeDialogResult
    {
        /// <summary>The chosen path of a file or folder dialog. Null cancels it.</summary>
        public string Path;
        /// <summary>The button of a message box. 1 is ok or yes, 0 is no.</summary>
        public int Button = 1;
    }

    public class TinyFileDialog
    {
        /// <summary>
        /// Answers a native dialog in its place, so automation (the MCP server) never blocks on one.
        /// Returns null to show the dialog as usual.
        /// </summary>
        public static Func<NativeDialogRequest, NativeDialogResult> Interceptor;

        private static NativeDialogResult Intercept(string kind, string message, string fileName = null,
            List<FileFilter> filters = null, bool multiSelect = false)
        {
            var interceptor = Interceptor;
            if (interceptor == null)
                return null;

            var request = new NativeDialogRequest() { Kind = kind, Message = message, FileName = fileName, MultiSelect = multiSelect };
            if (filters != null)
            {
                foreach (var filter in filters)
                    request.Filters.Add(filter.Extension);
            }
            return interceptor(request);
        }

        [DllImport("tinyfiledialogs", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr tinyfd_openFileDialog(string aTitle,
            string aDefaultPathAndFile,
            int aNumOfFilterPatterns,
            string[] aFilterPatterns,
            string aSingleFilterDescription,
            int aAllowMultipleSelects);

        [DllImport("tinyfiledialogs", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr tinyfd_saveFileDialog(string aTitle,
            string aDefaultPathAndFile,
            int aNumOfFilterPatterns,
            string[] aFilterPatterns,
            string aSingleFilterDescription);

        [DllImport("tinyfiledialogs", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr tinyfd_selectFolderDialog(string aTitle, string aDefaultPathAndFile);

        [DllImport("tinyfiledialogs", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern int tinyfd_notifyPopup(string aTitle, string aMessage, string aIconType);
        [DllImport("tinyfiledialogs", CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern int tinyfd_messageBox(string aTitle, string aMessage, string aDialogTyle, string aIconType, int aDefaultButton);

        public static string OpenFileDialog(List<FileFilter> filters, string fileName, bool multiSelect)
        {
            var answer = Intercept("open", "Open File", fileName, filters, multiSelect);
            if (answer != null) return answer.Path;

            string[] filterList = toFilterArray(filters);
            fileName ??= Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return stringFromAnsi(tinyfd_openFileDialog("Open File", fileName, filterList.Length, filterList, "", multiSelect ? 1 : 0)); ;
        }

        private static bool _hasExportedBefore; //quick and dirty bool to prevent initial file dialog from opening in invalid directory

        public static string SaveFileDialog(List<FileFilter> filters, string fileName)
        {
            var answer = Intercept("save", "Save File", fileName, filters);
            if (answer != null) return answer.Path;

            string[] filterList = toFilterArray(filters);
            if (!_hasExportedBefore)
                fileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), fileName);
            _hasExportedBefore = true;
            return stringFromAnsi(tinyfd_saveFileDialog("Save File", fileName, filterList.Length, filterList, "")); ;
        }

        public static string SelectFolderDialog(string title, string defaultPathAndFile)
        {
            var answer = Intercept("folder", title, defaultPathAndFile);
            if (answer != null) return answer.Path;

            return stringFromAnsi(tinyfd_selectFolderDialog(title, defaultPathAndFile));
        }

        public static int MessageBoxInfoOk(string message)
        {
            var answer = Intercept("info", message);
            if (answer != null) return answer.Button;

            return tinyfd_messageBox("Map Studio", message, "ok", "info", 1);
        }

        public static int MessageBoxErrorOk(string message)
        {
            var answer = Intercept("error", message);
            if (answer != null) return answer.Button;

            return tinyfd_messageBox("Map Studio", message, "ok", "error", 1);
        }

        public static int MessageBoxInfoYesNo(string message)
        {
            var answer = Intercept("yesno", message);
            if (answer != null) return answer.Button;

            return tinyfd_messageBox("Map Studio", message, "yesno", "question", 2);
        }

        private static string[] toFilterArray(List<FileFilter> filters)
        {
            string[] filterList = new string[filters.Count];
            for (int i = 0; i < filters.Count; i++)
                filterList[i] = $"*{filters[i].Extension}";
            return filterList;
        }

        // for UTF-8/char
        private static string stringFromAnsi(IntPtr ptr)
        {
            return Marshal.PtrToStringAnsi(ptr);
        }
    }
}
