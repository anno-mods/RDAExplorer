using System.Collections.Generic;
using System.Linq;

namespace AnnoModificationManager4.Misc
{
    public class SaveFileDialog
    {
        public Microsoft.Win32.SaveFileDialog dialog = new ();

        public string InitialDirectory
        {
            get
            {
                return dialog.InitialDirectory;
            }
            set
            {
                dialog.InitialDirectory = value;
            }
        }

        public string Filter
        {
            get
            {
                return dialog.Filter;
            }
            set
            {
                dialog.Filter = value;
            }
        }

        public string FileName
        {
            get
            {
                return dialog.FileName;
            }
            set
            {
                dialog.FileName = value;
            }
        }

        public List<string> FileNames
        {
            get
            {
                return Enumerable.ToList(dialog.FileNames);
            }
        }

        public bool? ShowDialog()
        {
            if (dialog.ShowDialog() == true)
                return new bool?(true);
            return new bool?(false);
        }
    }
}
