using System.Collections.Generic;
using System.IO;

namespace XTensions
{
    public class User
    {
        public string Name { get; set; }
        public List<Profile> Profiles { get; set; }

        public User(string name, Profile p)
        {
            this.Name = name;
            this.Profiles = new List<Profile>() { p };
        }
    }

    public class Profile
    {
        public int ParentID { get; set; }
        public string Name { get; set; }
        public string Dirpath { get; set; }
        public bool KeyFile { get; set; }
        public bool LoginSignon { get; set; }

        public Profile(int parent, string pname)
        {
            this.ParentID = parent;
            this.Name = pname;
            this.Dirpath = Path.Combine(Path.GetTempPath(), parent + "_" + pname);
            Directory.CreateDirectory(this.Dirpath);
            this.KeyFile = false;
            this.LoginSignon = false;
        }
    }

}
