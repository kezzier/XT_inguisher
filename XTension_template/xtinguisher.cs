using RGiesecke.DllExport;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace XTensions
{
    public class XTinguisher
    {

        public static IntPtr _hVolume;
        private static bool running;
        public static string output_filename;
        private static string[] firepwd_files = new string[4] { "key3.db", "key4.db", "logins.json", "signons.sqlite" };
        public static List<User> users;
        public static int pwdcount;

        ///////////////////////////////////////////////////////////////
        /// X-Ways X-Tension calls
        /// 

        [DllExport]
        public static int XT_Init(CallerInformation nVersion, CallingProgramCapabilities nFlags, IntPtr hMainWnd, IntPtr lpReserved)
        {
            // If importing functions fails, we return -1 to prevent further use of the X-Tension.
            if (!ImportedMethods.Import()) return -1;
            running = false;
            users = new List<User>();
            pwdcount = 0;
            output_filename = string.Empty;

            return 1;
        }

        [DllExport]
        public static int XT_About(IntPtr hParentWnd, IntPtr lpReserved)
        {
            HelperMethods.OutputMessage("Get all passwords the user saved in Mozilla programmes.");
            return 0;
        }

        /// <summary>
        /// X-Tension must be initiated through refine volume snapshot.
        /// </summary>
        /// <param name="nOpType">How X-Tension is initiated.</param> 
        [DllExport]
        public static int XT_Prepare(IntPtr hVolume, IntPtr hEvidence, XTensionActionSource nOpType, IntPtr lpReserved)
        {
            if (nOpType == XTensionActionSource.VolumeSnapshotRefinement)
            {
                HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: Starting XTinguisher X-Tension for volume");
                running = true;
                _hVolume = hVolume;

                output_filename = HelperMethods.GetUserInput("Enter output file name (+ path) or Cancel for default", "");
                if (output_filename == "Clicked cancel") output_filename = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    $"{HelperMethods.GetCaseProperties().CaseTitle}_passwords.csv");
                if (!output_filename.EndsWith(".csv")) output_filename += ".csv";

                return 1;
            }
            else
            {
                HelperMethods.OutputMessage("This X-Tension can only be run from Refine Volume Snapshot.");
                return -3;
            }
        }

        [DllExport]
        public static long XT_ProcessItem(int nItemID, IntPtr lpReserved)
        {
            if (HelperMethods.ShouldStop())
            {
                HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: Stopping X-Tension");
                return -1;
            }

            var currfilename = HelperMethods.GetItemName(nItemID);
            if (firepwd_files.Contains(currfilename))
            {
                IntPtr hItem = HelperMethods.OpenItem(_hVolume, nItemID);
                string path = HelperMethods.GetProp(hItem).Path;

                if (Regex.Match(path, @".*\\Firefox\\Profiles\\.*").Success ||
                    Regex.Match(path, @".*\\\.mozilla\\firefox\\.*").Success ||  // linux
                    Regex.Match(path, @".*\\FirefoxPortable\\Data\\profile\\.*").Success)  // not tested with portable
                {
                    var parent = HelperMethods.GetItemParent(nItemID);
                    var pname = HelperMethods.GetItemName(parent);
                    CustomMethods.ProcessFile(hItem, path, currfilename, parent, pname);
                }

                HelperMethods.CloseItem(hItem);
            }

            return 0;
        }

        [DllExport]
        public static int XT_Done(IntPtr lpReserved)
        {
            if (running)
            {
                File.WriteAllText(output_filename, "user,URL,login,password\r\n");

                if (users.Count > 0)
                {
                    foreach (User u in users)
                    {
                        foreach (Profile p in u.Profiles)
                        {
                            if(p.KeyFile && p.LoginSignon) CustomMethods.Firepwd(p, u.Name);
                            Directory.Delete(p.Dirpath, true);
                        }
                    }
                }
                HelperMethods.OutputMessage($"[XTinguisher] {pwdcount} password(s) saved to {output_filename}");
            }
            else HelperMethods.OutputMessage("[XTinguisher] Dll loaded!");
            return 0;
        }

    }
}
