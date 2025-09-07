using System.Collections.Generic;
using System.Linq;

namespace AnnoModificationManager4.Misc
{
    public class OpenFileDialog
    {
        public Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog();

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

        public bool Multiselect
        {
            get
            {
                return dialog.Multiselect;
            }
            set
            {
                dialog.Multiselect = value;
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
