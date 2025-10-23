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

using Lib2;
using Lib3_ESAPI;
using SRS_AutoPlan;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;

namespace SRS_AutoPlan_app
{
    public static class Config
    {
        public static string PTV_objectives = ConfigurationManager.AppSettings["PTV_objectives"];

        public static string zHDRing_objectives = ConfigurationManager.AppSettings["zHDRing_objectives"];
        public static string zMDRing_objectives = ConfigurationManager.AppSettings["zMDRing_objectives"];
        public static string zGTVopt_objectives = ConfigurationManager.AppSettings["zGTVopt_objectives"];
        public static string zBuff_objectives = ConfigurationManager.AppSettings["zBuff_objectives"];

        public static string zBrainSubPTV_objectives = ConfigurationManager.AppSettings["zBrainSubPTV_objectives"];

        public static string OAR_objectives = ConfigurationManager.AppSettings["OAR_objectives"];

        public static string PhotonVMATOptimization = ConfigurationManager.AppSettings["PhotonVMATOptimization"];
        public static string PhotonVMATOptimization_Options = ConfigurationManager.AppSettings["PhotonVMATOptimization_Options"];

        public static string PhotonVolumeDose = ConfigurationManager.AppSettings["PhotonVolumeDose"];
        public static string PhotonVolumeDose_Options = ConfigurationManager.AppSettings["PhotonVolumeDose_Options"];

        //public static string PhotonIMRTOptimization = ConfigurationManager.AppSettings["PhotonIMRTOptimization"];

        //public static string CalculationGridSizeInCM = ConfigurationManager.AppSettings["CalculationGridSizeInCM"];


        public static List<string> MachineIDs = ConfigurationManager.AppSettings["MachineIDs"].Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        public static string MachineParameters = ConfigurationManager.AppSettings["ExternalBeamMachineParameters"];

        public static string BeamsParameters = ConfigurationManager.AppSettings["BeamsParameters"];
        public static string SetupBeamsParameters = ConfigurationManager.AppSettings["SetupBeamsParameters"];

        public static string NormalTissueObjective = ConfigurationManager.AppSettings["NormalTissueObjective"];

        public static List<string> Imp_OAR = ConfigurationManager.AppSettings["Imp_OAR"].Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();


        public static double Imp_OAR_PTV_distanceInCM = double.Parse(ConfigurationManager.AppSettings["Imp_OAR_PTV_distanceInCM"]);
    
        public static bool If_check_body = bool.Parse(ConfigurationManager.AppSettings["If_check_body"]);

        public static double BBCenter_to_UserOrigin_WarningLimitInCM = double.Parse(ConfigurationManager.AppSettings["BBCenter_to_UserOrigin_WarningLimitInCM"]);

    }



    public static class Parse_config
    {
        public static void SetCalculationOption_fromConfig(this ExternalPlanSetup cureps, string Calculation_Model, string config_string)
        {
            var options = config_string.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string opt in options)
            {
                var parts = opt.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                cureps.SetCalculationOption(Calculation_Model, parts[0], parts[1]);
            }
        }


        public static void Add_NormalTissueObjective_from_config(this ExternalPlanSetup cureps, string config_string)
        {
            var parts = config_string.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            cureps.OptimizationSetup.AddNormalTissueObjective(double.Parse(parts[0]), double.Parse(parts[1]), double.Parse(parts[2]), double.Parse(parts[3]), double.Parse(parts[4]));
        }

        public static ExternalBeamMachineParameters Create_ebmp_from_config(string MachineID, string ebmp_string)
        {
            var parts = ebmp_string.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            return new ExternalBeamMachineParameters(MachineID, parts[0], int.Parse(parts[1]), parts[2], parts[3]);
        }


        public static void Create_beams_from_config(this ExternalPlanSetup cureps, string beams_config_string, List<Point3D> PTVCenters, VVector isocenter, ExternalBeamMachineParameters ebmp)
        {
            var beams = beams_config_string.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string beam1 in beams)
            {
                var parts = beam1.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                string BeamName = parts[0];
                double tableAngle = double.Parse(parts[1]);
                double gantryAngle = double.Parse(parts[2]);
                double gantryStop = double.Parse(parts[3]);

                cureps.Add_SRS_Beam(tableangle: tableAngle, PTVCenters, ebmp, gantryAngle, gantryStop, BeamName, isocenter);
            }
        }


        public static void Create_SetupBeams_from_config(this ExternalPlanSetup cureps, string Setupbeams_config_string, VVector isocenter, ExternalBeamMachineParameters ebmp)
        {
            var beams = Setupbeams_config_string.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string beam1 in beams)
            {
                var parts = beam1.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                string BeamName = parts[0];
                double tableAngle = double.Parse(parts[1]);
                double gantryAngle = double.Parse(parts[2]);
                double jaw_x1 = double.Parse(parts[3]);
                double jaw_y1 = double.Parse(parts[4]);
                double jaw_x2 = double.Parse(parts[5]);
                double jaw_y2 = double.Parse(parts[6]);

                var jawPositions = new VRect<double>(jaw_x1, jaw_y1, jaw_x2, jaw_y2);

                cureps.Add_Setup_Beam(tableAngle, jawPositions, 0, ebmp, gantryAngle, BeamName, isocenter);

            }
        }


        public static void parse_n_add_OAR_objective(this PlanSetup cureps, string objs_string)
        {
            var objs = objs_string.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string obj in objs)
            {
                var parts = obj.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                Structure str = cureps.StructureSet.get_or_null(parts[0]);

                if (str == null)
                {
                    Informer.Inform($"\nWarning: [{parts[0]}] doesn't exist in structure set. No objective added for it."); 
                    continue;
                }

                if (str.IsEmpty)
                {
                    Informer.Inform($"\nWarning: [{parts[0]}] exists in structure set, but it is empty.");
                    continue;
                }

                OptimizationObjectiveOperator ooo = parse_ooo(parts[1]);
                double limit_dose = double.Parse(parts[2]);
                double Percent_volume = double.Parse(parts[3]);
                double OPT_priority = double.Parse(parts[4]);

                cureps.OptimizationSetup.AddPointObjective(str, ooo, new DoseValue(limit_dose, "Gy"), Percent_volume, OPT_priority);
            }
        }


        static OptimizationObjectiveOperator parse_ooo(string ooo_string)
        {
            if (ooo_string.ToLower() == "upper") { return OptimizationObjectiveOperator.Upper; }
            else if (ooo_string.ToLower() == "lower") { return OptimizationObjectiveOperator.Lower; }
            else { throw new Exception($"Configuration string for OptimizationObjectiveOperator has to be upper/lower. The actual value is [{ooo_string}] here."); }
        }


        public static void parse_n_add(this PlanSetup cureps, Structure str, string objs_string, double RxDose)
        {
            var objs = objs_string.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            foreach(string obj in objs)
            {
                var parts = obj.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                OptimizationObjectiveOperator ooo = parse_ooo(parts[0]);

                double Rx_dose_scale = double.Parse(parts[1]);
                double Percent_volume = double.Parse(parts[2]);
                double OPT_priority = double.Parse(parts[3]);

                double dose_offset = parts.Length == 5 ? double.Parse(parts[4]) : 0;

                cureps.OptimizationSetup.AddPointObjective(str, ooo, new DoseValue(RxDose * Rx_dose_scale + dose_offset, "Gy"), Percent_volume, OPT_priority);
            }
        }
    }

}
