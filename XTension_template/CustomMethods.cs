using System;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Security.Policy;
using System.Xml.Linq;

namespace XTensions
{
    internal class CustomMethods
    {

        public static void ProcessFile(IntPtr hItem, string path, string currfilename, int parent, string pname)
        {
            if (pname.Contains(".default"))
            {
                Profile profile = null;
                var uname = CustomMethods.Get_uname(path);
                User user = XTinguisher.users.FirstOrDefault(u => u.Name.Equals(uname));
                if (user != null)
                {
                    profile = user.Profiles.FirstOrDefault(p => p.ParentID.Equals(parent));
                    if (profile == null)
                    {
                        profile = new Profile(parent, pname);
                        user.Profiles.Add(profile);
                    }
                }
                else
                {
                    profile = new Profile(parent, pname);
                    XTinguisher.users.Add(new User(uname, profile));
                }

                CustomMethods.Prep_temp(hItem, profile.Dirpath, currfilename);
                switch (currfilename)
                {
                    case "key3.db":
                    case "key4.db":
                        profile.KeyFile = true;
                        break;
                    case "logins.json":
                    case "signons.sqlite":
                        profile.LoginSignon = true;
                        break;
                }
            }
        }

        public static void Prep_temp(IntPtr hItem, string dir, string dbname)
        {
            // create temp file 
            string filename = Path.Combine(dir, dbname);
            FileInfo fi = new FileInfo(filename);

            // add data to temp file
            byte[] item_file = HelperMethods.ReadItem(hItem);
            File.WriteAllBytes(filename, item_file);
        }

        public static string[] StartProcess(string exe, string cmd)
        {
            Process p = new Process();
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.StartInfo.FileName = exe;
            p.StartInfo.Arguments = cmd;
            p.StartInfo.CreateNoWindow = true;
            p.Start();
            string output = p.StandardOutput.ReadToEnd();
            string error = p.StandardError.ReadToEnd();
            p.WaitForExit();

            return new string[] { output, error };
        }

        public static int Firepwd(Profile p, string uname, string masterpwd = "")
        {
            HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: Getting passwords for {uname}:{p.Name}...");
            string cmd = $"& py \'{AppDomain.CurrentDomain.BaseDirectory}XTensions\\Tools\\firepwd.py\' -d \'{p.Dirpath}\'";
            if (masterpwd != "") cmd += $" -p \'{masterpwd}\'";
            string[] oe = StartProcess("powershell.exe", cmd);

            string[] output = Get_split(oe[0], "\r\n");
            switch (output[0])
            {
                case "password check error, Master Password is certainly used, please provide it with -p option":
                case "password check? False":
                    HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD ERROR] Master password required / Incorrect master password");
                    // get master password
                    masterpwd = HelperMethods.GetUserInput($"Enter master pwd for user {uname}", "");
                    if (masterpwd == "Clicked cancel")
                    {
                        HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD] Stopped password retrieval for {uname}:{p.Name}");
                        return -1;
                    }
                    Firepwd(p, uname, masterpwd);
                    break;
                case "cannot find key4.db or key3.db":
                case "missing logins.json or signons.sqlite":
                    HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD ERROR] Files not found");
                    return -1;
                case "password check? True":
                    switch (output[1])
                    {
                        case "no saved login/password":
                            HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD] No saved logins");
                            return 0;
                        case "Error: Unexpected key length":
                            HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD ERROR] Encryption type could not be determined");
                            return -1;
                        case "decrypting login/password pairs":
                            FillCsv(output, uname);
                            return 0;
                    }
                    HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD] Unexpected output");
                    return -1;
                case "no stored passwords":
                    HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD] No passwords stored for user {uname}");
                    return 0;
                case "decrypting login/password pairs":
                    FillCsv(output, uname);
                    return 0;
                case "":
                    HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [ERROR] Powershell error message:\n{oe[1]}");
                    return -1;
                default:
                    HelperMethods.OutputMessage($"{DateTime.Now.TimeOfDay}: [FIREPWD ERROR] {output[0]}");
                    return -1;
            }
            return 0;
        }

        public static void FillCsv(string[] output, string uname)
        {
            using (StreamWriter writer = new StreamWriter(XTinguisher.output_filename, true))
            {
                foreach (string l in output.Skip(3))
                {
                    if (l != "")
                    {
                        writer.WriteLine(uname + "," + l);
                        XTinguisher.pwdcount += 1;
                    }
                }
            }
        }

        public static string[] Get_split(string el, string del)
        {
            return el.Split(new string[] { del }, StringSplitOptions.None);
        }

        public static string Get_uname(string path)
        {
            string[] p = Get_split(path, "\\");
            //linux
            if (p[0].Contains("home")) return p[1];
            else if(p[1].Contains("home")) return p[2];
            //windows
            else if (p.Contains("AppData")) return p[(Array.IndexOf(p, "AppData") - 1)];
            // macos
            else if(p[1].Contains(" - ") || p[0] == "") return p[3];
            else return p[2];
        }

    }
}
