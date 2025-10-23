//NOTICE: © 2022 The Regents of the University of Michigan
//The Chuck Mayo Lab - https://medicine.umich.edu/dept/radonc/research/research-laboratories/physics-laboratories 
//The software is solely for non-commercial, non-clinical research and education use in support of the publication.
//It is a decision support tool and not a surrogate for professional clinical guidance and oversight.
//The software calls APIs that are owned by Varian Medical Systems, Inc. (referred to here as Varian),
//and you should be aware you will need to obtain an API license from Varian in order to be able to use those APIs.
//Extending the [No Liability] aspect of these terms, you agree that as far as the law allows,
//Varian and Michigan will not be liable to you for any damages arising out of these terms or the use or nature of the software,
//under any kind of legal claim, and by using the software, you agree to indemnify the licensor and Varian in the event that the
//licensor or Varian is joined in any lawsuit alleging injury or death or any other type of damage (e.g., intellectual property infringement)
//arising out of the dissemination or use of the software.

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using AP_lib;
using AutoPlan_VMs;
using Logger3_namespace;

namespace SRS_AutoPlan_app
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {

        string version = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        string appName = Assembly.GetExecutingAssembly().GetName().Name.Split(new string[] { "_v" }, StringSplitOptions.None).First() + " v" + Assembly.GetExecutingAssembly().GetName().Version.ToString();

        string logFileName = @"\\uhrofilespr1\EclipseScripts\Aria15\Data\SRSAutoPlan\log_" +
            Environment.UserName.Replace(@"\", "_").Replace(@"/", "_").Replace(":", "_") +
            DateTime.Now.ToString("_yyyy_MM") + ".txt";

        logger2 logger;

        private void Application_Startup(object sender, StartupEventArgs e)
        {

            logger = new logger2(logFileName, AP_lib.Log_levels.info);

            Log3_static.initiate_logger3(logFileName, Logger3_namespace.Log_levels.info);


            logger.WriteLine("", AP_lib.Log_levels.info);
            logger.WriteLine("", AP_lib.Log_levels.info);
            logger.WriteLine("", AP_lib.Log_levels.info);
            logger.WriteLine("", AP_lib.Log_levels.info);

            logger.WriteLine($"SRS AutoPlan START {Assembly.GetExecutingAssembly().Location}; {version}", AP_lib.Log_levels.info);

            using (VMS.TPS.Common.Model.API.Application app = VMS.TPS.Common.Model.API.Application.CreateApplication())
            {
                AP_SRS_VM vm = new AP_SRS_VM(app, logger, appName);

                MainWindow main = new MainWindow(vm, appName);

                main.ShowDialog();

                app.SaveModifications();
                app.ClosePatient();

                //ConsoleExt.WriteLineWithBackground("\n\nProgram finished.\n");
                Console.WriteLine("After inspecting the above plan summary, type in YES or Y and then press Enter Key to close this program.");
            }

        }



        private void Application_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {

            MessageBox.Show("An unhandled exception just occurred: \n\n" 
                + e.Exception.Message, 
                appName, 
                MessageBoxButton.OK, MessageBoxImage.Warning);

            logger.WriteLine(e.Exception.ToString(), AP_lib.Log_levels.error);

            e.Handled = true;
        }

    }
}

