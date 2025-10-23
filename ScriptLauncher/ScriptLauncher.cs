using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;


/* written by Carlos Anderson
 */

namespace VMS.TPS
{
    public class Script
    {
        public void Execute(ScriptContext context)
        {
            try
            {
                VVector isocenterxxx = new VVector(); isocenterxxx.x = 0.3; // Just force to use using VMS.TPS.Common.Model.Types;
                Patient patientxxx = null; if (patientxxx != null) { int i = 3; i = i / 3; };  // Dummy reference to workaround ESAPI bug

                Process.Start(AppExePath());
            }
            catch (Exception)
            {
                MessageBox.Show($"Failed to start standAlone application: {AppExePath()}\n\nThere can only be a single .exe file in the folder.");
            }
        }

        private string AppExePath()
        {
            return FirstExePathIn(AssemblyDirectory());
        }

        private string FirstExePathIn(string dir)
        {
            // Launch the only standalone exe file in the same folder in Eclipse
            return Directory.GetFiles(dir, "*.exe").Single();
        }

        private string AssemblyDirectory()
        {
            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }
    }
}