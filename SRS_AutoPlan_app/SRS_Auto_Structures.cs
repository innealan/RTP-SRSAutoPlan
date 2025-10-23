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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;
using OutcomesStatsLibrary;
using System.Diagnostics;
using SRSDetailsExtract;
using SRS_AutoPlan_app;
using AP_lib;
using System.Runtime.CompilerServices;
using Logger3_namespace;
using Log_levels = AP_lib.Log_levels;

namespace SRS_AutoPlan
{
    public class SRS_Auto_Structures
    {
        public SRS_Auto_Structures(VMS.TPS.Common.Model.API.Application app, StructureSet strset, logger2 logger, string appName, string patientID)
        {
            this.logger = logger;
            this.appName = appName;
            this.patientID = patientID;

            strSet = strset;
            strs = strSet.Structures;
            _app = app; // this is only used in the AutoPlan function.
        }

        public SRS_Auto_Structures(StructureSet strset, logger2 logger, string appName)
        {
            this.logger = logger;
            this.appName = appName;

            strSet = strset;
            strs = strSet.Structures;
        }



        VMS.TPS.Common.Model.API.Application _app;
        logger2 logger;
        string appName;
        string patientID;

        StructureSet strSet;
        IEnumerable<Structure> strs;

        public bool sucess_Scan_n_Check_PTVnGTV = false;
        public bool sucess_Create_OPT_Structures = false;
        public bool sucess_AutoPlan_SRS = false;


        public const string zsn = "ztemp_str_SRSAS"; // a unique name to make reduce the chance that it clashes with any existing strucutres.
        //const string DICOM_type_for_new_str = "CONTROL";
        const string DICOM_type_for_new_str = "ORGAN";
        
        string msg = "";
        string msg_fatal = "";
        MessageBoxResult res;
        public List<PTV_n_Rings> PTV_n_Rings_list = new List<PTV_n_Rings>();

        Structure brain;
        List<string> PTVList_IDs;
        List<string> GTVList_IDs;
        List<string> PTVnamesList;
        List<string> GTVnamesList;
        List<string> HDRingList_IDs;
        List<string> MDRingList_IDs;
        List<string> OtherRings;
        List<string> OtherPTVsName;
        StructureSetSummary PreSet;
        Structure zBrainSub;
        string zBrainSubName = "zBrain-PTV+05";

        List<zBuffxxyy> BuffToBeAdded = new List<zBuffxxyy>();
        List<zBuffxxyy> BuffToBeRecreated = new List<zBuffxxyy>();


        public async Task Scan_n_Check_PTVnGTV(bool if_require_approval = true)
        {
            Informer.Inform("Check User Origin with BBs ..."); await Task.Delay(100);

            Structure zBB_L = strSet.get_or_null("zBB_L");
            Structure zBB_R = strSet.get_or_null("zBB_R");
            Structure zBB_V = strSet.get_or_null("zBB_V");

            if(zBB_L == null || zBB_R == null || zBB_V == null)
            {
                Informer.Inform("\nNot all zBB_L, zBB_R, and zBB_V exist. Will not compare BB center to User Origin.\n"); await Task.Delay(100);
            }
            else
            {
                VVector B1 = zBB_R.CenterPoint, B2 = zBB_L.CenterPoint, B3 = zBB_V.CenterPoint;

                double scale = (B3.x - B1.x) / (B2.x - B1.x);

                Point3D BBcenter = new Point3D(B3.x, B1.y + (B2.y - B1.y) * scale, B1.z + (B2.z - B1.z) * scale);

                Point3D userOrigin = strSet.Image.UserOrigin.VVectorToPoint3D();

                double diff = userOrigin.DistanceTo(BBcenter);

                if (diff > Config.BBCenter_to_UserOrigin_WarningLimitInCM * 10)
                {
                    string msg_BBCenter = $"The cross point of zBB_L, zBB_R, and zBB_V is [{BBcenter.ToString_round()}], which is [{diff.ToString("#.##")}mm] away from UserOrigin [{userOrigin.ToString_round()}]\n";
                    
                    MessageBox.Show(msg_BBCenter);

                    Informer.Inform(msg_BBCenter); await Task.Delay(100);
                }
                else
                {
                    string msg_BBCenter = $"The cross point of zBB_L, zBB_R, and zBB_V is [{BBcenter.ToString_round()}], which is [{diff.ToString("#.##")}mm] away from UserOrigin [{userOrigin.ToString_round()}]\n";

                    Informer.Inform(msg_BBCenter); await Task.Delay(100);
                }
            }

            Structure s0 = strSet.Get_or_Create_zTemp_str(zsn);


            // Scan for PTVxx and GTVxx
            Informer.Inform("Scan for PTVs and GTVs..."); await Task.Delay(100);

            var allStrNames = strSet.Structures.Select(t => t.Id).ToList();



            for (int i = 0; i < 1000; i++)
            {
                string ixx = i.ToString("00");

                if(i >= 100)
                {
                    ixx = i.ToString("000");
                }
                
                string ptv_i = "PTV" + ixx;
                string gtv_i = "GTV" + ixx;
                string hdr_i = "zHDRing" + ixx;
                string mdr_i = "zMDRing" + ixx;
                string zgtv_i = "zGTV" + ixx + "opt";

                bool has_PTV_i_caret_nn = allStrNames.has_ID_caret_nn(ptv_i);

                bool has_GTV_i = allStrNames.has_ID(gtv_i);

                if(!has_PTV_i_caret_nn && !has_GTV_i)
                {
                    continue;
                }

                if (has_PTV_i_caret_nn && !has_GTV_i)
                {
                    msg_fatal += gtv_i + " doesn't exist for " + strSet.get_caret_nn(ptv_i).Id + " Please check.\n";
                }

                if (!has_PTV_i_caret_nn && has_GTV_i)
                {
                    msg_fatal += ptv_i + " doesn't exist for " + gtv_i + " Please check.\n";
                }

               
                if (has_PTV_i_caret_nn || has_GTV_i)
                {
                    PTV_n_Rings set_i = new PTV_n_Rings(i);

                    set_i.ixx = ixx;

                    if (has_PTV_i_caret_nn) set_i.PTVxx_Id = allStrNames.get_ID_caret_nn(ptv_i);
                    if (has_GTV_i) set_i.GTVxx_Id = allStrNames.get_ID(gtv_i);

                    //if (set_i.PTVxx != null && set_i.PTVxx.IsEmpty) { msg_fatal += ptv_i + " is empty.\n";  }
                    //if (set_i.GTVxx != null && set_i.GTVxx.IsEmpty) { msg_fatal += gtv_i + " is empty.\n";  }

                    if (set_i.PTVxx_Id != null) set_i.vol_PTV = Math.Round(strSet.get_Simple(set_i.PTVxx_Id).Volume, 2);

                    if (strSet.has(hdr_i)) set_i.zHDRingxx_Id = allStrNames.get_ID(hdr_i);
                    if (strSet.has(mdr_i)) set_i.zMDRingxx_Id = allStrNames.get_ID(mdr_i);
                    if (strSet.has(zgtv_i)) set_i.zGTVxxopt_Id = allStrNames.get_ID(zgtv_i);

                    PTV_n_Rings_list.Add(set_i);
                }
            }



            
            PTVnamesList = PTV_n_Rings_list.Where(t => t.PTVxx_Id != null).Select(t => t.PTVxx_Id).ToList();

            OtherPTVsName = allStrNames.Where(s => Regex.Match(s, "^PTV", RegexOptions.IgnoreCase).Success).Select(s => s).ToList().Except(PTVnamesList).ToList();



            // If there is no PTV
            if (PTVnamesList.Count == 0)
            {
                msg = "No standardized PTVxx structure is found in this plan.\nYou must first contour and approve PTVxx before using this script \n(e.g. PTV01, PTV02, ... PTV14, etc.)\n\n" +
                    (OtherPTVsName.Any() ? "While some PTV related structure(s) are detected:\n\n" + string.Join(", ", OtherPTVsName) +
                    "\n\nIf you think some of the above structures are PTVxx, please rename them properly according to TG263" : "") +
                    "\n\nProgram quit.";

                MessageBox.Show(msg, appName);
                logger.WriteLine(msg.Replace("\n", " "), Log_levels.info);
                return;
            }

            if (OtherPTVsName.Any())
            {
                msg = "Some PTV related structure(s) are detected but not included in the PTVxx list (no HD/MD rings or buffers will be created for them):\n\n" +
                    string.Join(", ", OtherPTVsName) +
                    "\n\nIf you think some of the above structures are proper PTVxx and should be included, please cancel this scritp and return to Eclipse to rename them properly according to TG263" +
                    "\n\nOnly 1000 PTVs (00 to 999) are supported at this moment." + 
                    "\n\nDo you want to continue?";

                var res = MessageBox.Show(msg, appName, MessageBoxButton.OKCancel);
                
                logger.WriteLine(msg.Replace("\n", " "), Log_levels.info);

                if(res == MessageBoxResult.Cancel)
                {
                    return;
                }
            }


            Informer.Inform($"{PTVnamesList.Count} PTVs found in this structure set."); await Task.Delay(100);


            PTVList_IDs = PTV_n_Rings_list.Select(t => t.PTVxx_Id).ToList();
            GTVList_IDs = PTV_n_Rings_list.Select(t => t.GTVxx_Id).ToList();


            // Require All PTVs and GTVs be high-resolution
            Informer.Inform("Check if all PTVs and GTVs in High Resolution."); await Task.Delay(100);

            var lowRes_PTVnGTV_IDs = strSet.Structures
                .Where(s => !s.IsHighResolution && 
                (PTVList_IDs.Contains(s.Id) || GTVList_IDs.Contains(s.Id))
                ).Select(t => t.Id);


            if (lowRes_PTVnGTV_IDs.Any())
            {
                msg_fatal += "\nAll PTV and GTV structures need to be in high-resolution. But the following PTV and/or GTV are not in high-resolution:\n" + string.Join(", ", lowRes_PTVnGTV_IDs) + "\n\n";

                //foreach (Structure str in lowRes_PTVnGTV) str.ConvertToHighResolution(); // This won't be saved. But will throw an error when approved.

                //MessageBox.Show(msg, appName); logger.WriteLine(msg.Replace("\n", " ")); return;
            }


            if (if_require_approval)
            {
                // Require all PTV and GTVstructures be approved.
                Informer.Inform("Check if all PTVs and GTVs are approved."); await Task.Delay(100);

                var unapproved_ptvs_IDs = strSet.Structures.Where(t => t.GetApprovalStatus() != StructureApprovalStatus.Approved && PTVList_IDs.Contains(t.Id));
                
                var unapproved_gtvs_IDs = strSet.Structures.Where(t => t.GetApprovalStatus() != StructureApprovalStatus.Approved && GTVList_IDs.Contains(t.Id));
                
                if (unapproved_ptvs_IDs.Any() || unapproved_gtvs_IDs.Any())
                {
                    msg_fatal += "\nThe following PTV and/or GTV structure(s) need to be approved:\n" + string.Join(", ", unapproved_ptvs_IDs.Union(unapproved_gtvs_IDs)) + "\n\n";

                    //MessageBox.Show(msg, appName); logger.WriteLine(msg.Replace("\n", " ")); return;
                }
            }


            Structure body = strs.Single(x => x.DicomType == "EXTERNAL");


            Informer.Inform("Check for stray pixels...\n"); await Task.Delay(100);

            // Check stray pixels for PTVs and GTVs
            msg = "";

            List<Structure> Structures_to_Check_Contours = strSet.Structures.Where(t => PTVList_IDs.Contains(t.Id) || GTVList_IDs.Contains(t.Id)).ToList();
            
            if(Config.If_check_body) Structures_to_Check_Contours.Add(body);

            foreach (var str in Structures_to_Check_Contours)
            {
                //Informer.Inform($"Check for stray pixels {str.Id}...\n"); await Task.Delay(100);

                var cc = Esapi_exts.ContoursSummary(strSet, str.Id);

                if (cc.Count == 0) continue;

                if (cc.Last().z - cc.First().z != cc.Count - 1)
                {
                    for (int i = 0; i < cc.Count - 1; i++)
                    {
                        if (cc[i].z < cc[i + 1].z - 1)
                        {
                            msg += $"{str.Id} has a gap in its contour between plane z: {cc[i].zplane / 10d:0.00}cm and z: {cc[i + 1].zplane / 10d:0.00}cm\n";
                        }
                    }
                }

                if (cc.Any(x => x.nsegonplane > 1))
                {
                    var conSum1 = cc.OrderByDescending(x => x.nsegonplane).First();

                    msg += $"{str.Id} has up to {conSum1.nsegonplane} segments on at least 1 plane, including z: {conSum1.zplane / 10d:0.00}cm\n";
                }

                if (cc.Any(x => x.nptsinseg < 4))
                {
                    var conSum1 = cc.First(x => x.nptsinseg < 4);

                    msg += $"{str.Id} has segment with fewer than 4 points on at least 1 plane including z: {conSum1.zplane / 10d:0.00}cm\n\n";
                }
            }

            if (msg != "")
            {
                msg += "\nThe above structures may have stray pixels.\n\nDo you still want to continue with the script?";

                res = MessageBox.Show(msg, appName, MessageBoxButton.YesNo);

                if (res == MessageBoxResult.No)
                {
                    return;
                }
            }
            msg = "";

            Structures_to_Check_Contours.Clear();


            Structure s1 = strSet.Get_or_Create_zTemp_str(zsn);

            PreSet = strSet.Generate_StructureSetSummary(LogPoint.StartValues);


            // Check if GTVxx is located within PTVxx, by GTVxx.Sub(PTVxx) == 0;
            Informer.Inform("Check if GTV is within PTV."); await Task.Delay(100);

            for (int i = 0; i < PTV_n_Rings_list.Count; i++)
            {
                var set_i = PTV_n_Rings_list[i];

                //if (set_i.PTVxx == null || set_i.GTVxx == null) continue;

                //Informer.Inform($"Check if {set_i.GTVxx.Id} is within {set_i.PTVxx.Id}....\n"); await Task.Delay(100);

                if (strSet.get_Simple(set_i.PTVxx_Id).IsHighResolution == strSet.get_Simple(set_i.GTVxx_Id).IsHighResolution)
                {
                    s1.SegmentVolume = strSet.get_Simple(set_i.GTVxx_Id).Sub(strSet.get_Simple(set_i.PTVxx_Id));

                    if (!s1.IsEmpty)
                    {
                        msg_fatal += $"\n\n{set_i.GTVxx_Id} have parts ({s1.Volume}cc) outside of {set_i.PTVxx_Id}.";

                        //var res2 = MessageBox.Show(msg, appName, MessageBoxButton.YesNo);
                        //logger.WriteLine(msg);

                        //if (res2 == MessageBoxResult.No) { return; }
                    }
                }
                //else // not needed here, since we already checked that both PTV and GTV in High Resolution.
                //{
                //    MessageBox.Show($"{set_i.PTVxx.Id} and {set_i.GTVxx.Id} are not the same resolution. \n\nProgram quit.", appName);
                //    return;
                //}
            }



            // Check if PTVs have gap in numbering.
            Informer.Inform("Check if there is a gap in PTVs."); await Task.Delay(100);

            if (PTV_n_Rings_list.Count != PTV_n_Rings_list.Last().xx - PTV_n_Rings_list.First().xx + 1)
            {
                msg = "There is a gap in PTV numbering: " + string.Join(", ", PTVnamesList) + "\n\nDo you want to continue?";
                var res1 = MessageBox.Show(msg, appName, MessageBoxButton.YesNo);
                logger.WriteLine(msg.Replace("\n", " "), Log_levels.info);
                if (res1 == MessageBoxResult.No) { return; }
            }



            string brain_name = "";

            if (strSet.has("brain"))
            {
                brain_name = strSet.get("brain").Id;
            }
            else
            {
                var brain_matches = strs.Where(x => Regex.Replace(x.Id, @"\d$", "").ToLower() == "brain").ToList();

                if (brain_matches.Count > 1)
                {
                    msg_fatal += $"\n\nThere are {brain_matches.Count} Brain structures found: [{string.Join(",", brain_matches.Select(t => t.Id))}]. Cannot decide which is Brain.\n";
                }
                else if (brain_matches.Count == 1)
                {
                    brain_name = brain_matches.Single().Id;
                }
                else
                {
                    msg_fatal += $"\n\nNo Brain structure detected in this structure set.\n";
                }
            }
            
            Informer.Inform($"\nBrain structure selected: [{brain_name}]\n"); await Task.Delay(100);

            if (!string.IsNullOrEmpty(brain_name))
            {
                brain = strSet.get(brain_name);

                if (brain.IsEmpty || brain.Volume <= 0)
                {
                    msg_fatal += "Brain structure is empty or have 0cc volume. Please check.\n";

                    //MessageBox.Show(msg, appName); logger.WriteLine(msg.Replace("\n", " ")); return;
                }

                // Try to convert Brain to high-resolution.
                if (brain.IsHighResolution == false)
                {
                    if (brain.CanConvertToHighResolution())
                    {
                        brain.ConvertToHighResolution();
                        msg = "Converted " + brain.Id + " to High Resolution."; logger.WriteLine(msg, Log_levels.info);
                    }
                    else
                    {
                        msg_fatal += "Cannot convert existing structure " + brain.Id + " to high resolution.\n";

                        //MessageBox.Show(msg, appName); logger.WriteLine(msg.Replace("\n", " ")); return;
                    }
                }

            }





            Informer.Inform("Check if buffer structures need to be created ..."); await Task.Delay(100);

            List<string> StrsToBeRecreated = new List<string>();


            // test whether zBuffxxyy need to be created or not
            for (int i = 0; i < PTV_n_Rings_list.Count - 1; i++)
            {
                for (int j = i + 1; j < PTV_n_Rings_list.Count; j++)
                {
                    //if (PTV_n_Rings_list[i].PTVxx == null || PTV_n_Rings_list[j].PTVxx == null) continue;

                    //if (PTV_n_Rings_list[i].PTVxx.IsHighResolution != PTV_n_Rings_list[j].PTVxx.IsHighResolution) continue;

                    s1.SegmentVolume = strSet.get_Simple(PTV_n_Rings_list[i].PTVxx_Id).Margin(5)
                                  .And(strSet.get_Simple(PTV_n_Rings_list[j].PTVxx_Id).Margin(5));


                    // substract PTVs with 1mm margin
                    // This is very time consumming, think about comment out.

                    //if (s1.Volume > 0)
                    //{
                    //    foreach (string ptv_id in PTV_n_Rings_list.Select(t => t.PTVxx_Id))
                    //    {
                    //        s1.SegmentVolume = s1.Sub(strSet.get_Simple(ptv_id).SegmentVolume);   // !!! inconsistent with later s1.Sub(strSet.get_Simple(ptv_Id).Margin(1));
                    //    }

                    //}


                    if (s1.Volume > 0)
                    {
                        string buffName1 = "zBuff" + PTV_n_Rings_list[i].ixx + PTV_n_Rings_list[j].ixx;

                        var buff1 = new zBuffxxyy(buffName1)
                        {
                            xx = i,
                            yy = j,
                            ixx = PTV_n_Rings_list[i].ixx,
                            iyy = PTV_n_Rings_list[j].ixx
                        };

                        if (strSet.has(buffName1))
                        {
                            BuffToBeRecreated.Add(buff1);
                            //Informer.Inform($"{buffName1} will be re-created"); await Task.Delay(100);

                        }
                        else
                        {
                            BuffToBeAdded.Add(buff1);
                            //Informer.Inform($"{buffName1} will be added"); await Task.Delay(100);
                        }
                    }
                }
            }



            HDRingList_IDs = PTV_n_Rings_list.Where(t => t.zHDRingxx_Id != null).Select(t => t.zHDRingxx_Id).ToList();

            MDRingList_IDs = PTV_n_Rings_list.Where(t => t.zMDRingxx_Id != null).Select(t => t.zMDRingxx_Id).ToList();




            OtherRings = strs.Where(s => Regex.Match(s.Id, "Ring", RegexOptions.IgnoreCase).Success).Select(s => s.Id).ToList().Except(HDRingList_IDs).Except(MDRingList_IDs).ToList();


            Informer.Inform($"Check if zBrain-PTV+05 exists"); await Task.Delay(100);

            //Setup zBrain-PTV+05 structure and populate with Brain structure
            zBrainSub = null;
            if (strSet.has(zBrainSubName))
            {
                zBrainSub = strSet.get(zBrainSubName);
                OtherPTVsName.Remove(zBrainSub.Id);
            }

            if (zBrainSub != null) StrsToBeRecreated.Add(zBrainSub.Id);

            StrsToBeRecreated.AddRange(PTV_n_Rings_list.Where(t => t.zHDRingxx_Id != null).Select(t => t.zHDRingxx_Id));
            StrsToBeRecreated.AddRange(PTV_n_Rings_list.Where(t => t.zMDRingxx_Id != null).Select(t => t.zMDRingxx_Id));
            StrsToBeRecreated.AddRange(PTV_n_Rings_list.Where(t => t.zGTVxxopt_Id != null).Select(t => t.zGTVxxopt_Id));
            StrsToBeRecreated.AddRange(BuffToBeRecreated.Select(t=> t.name).ToList());


            Informer.Inform($"Check approval status..."); await Task.Delay(100);

            List<string> StrsToBeRecreatedButApproved = StrsToBeRecreated.Where(t => strs.Single(s => s.Id == t).GetApprovalStatus() == StructureApprovalStatus.Approved).Select(t => t).ToList();

            if (StrsToBeRecreatedButApproved.Any())
            {
                msg_fatal += "The following structure(s) need to be recreated by this script, but they are approved already. Please unapprove these structures first.\n" + string.Join(", ", StrsToBeRecreatedButApproved) + "\n\n";

                //MessageBox.Show(msg, appName); logger.WriteLine(msg.Replace("\n", " ")); return;
            }


            if(msg_fatal != "")
            {
                MessageBox.Show("Issues with selected structure set:\n\n" + msg_fatal + "\n\nProgram quit.", appName); 
                logger.WriteLine(msg_fatal.Replace("\n", " "), Log_levels.error); 
                return;
            }

            sucess_Scan_n_Check_PTVnGTV = true;

        }


        static Structure s2;

        static SegmentVolume Get_HD_SegmentVolume(Structure str)
        {
            if (str.IsHighResolution)
                return str.SegmentVolume;
            else
            {
                s2.SegmentVolume = str.SegmentVolume;
                s2.ConvertToHighResolution();
                return s2.SegmentVolume;
            }
        }





        public async Task<ExternalPlanSetup> Create_OPT_Structures(string courseID, string planID) // =======================================================================================================
        {

            if (!PTV_n_Rings_list.Any())
            {
                throw new Exception("No PTV detected yet. You may want to run Scan_n_Check_PTVnGTV() first.");
            }

            if (!sucess_Scan_n_Check_PTVnGTV)
            {
                throw new Exception("PTV scan and check was not successful. You must pass Scan_n_Check_PTVnGTV() with success first.");
            }


            Structure s1 = strSet.Get_or_Create_zTemp_str(zsn);

            ExternalPlanSetup cureps = null;
            

            //List<string> StrsToBeRecreatedButWithTypeNone = StrsToBeRecreated.Where(t => strs.Single(s => s.Id == t).DicomType == "").Select(t => t).ToList();

            //if (StrsToBeRecreatedButWithTypeNone.Any())
            //{
            //    msg = "The following structure(s) need to be recreated by this script, but their DICOM type is empty. The script cannot remove and recreate a structure of empty type. Please assign a type to them first, or simply delete them manually.\n\n" + string.Join(", ", StrsToBeRecreatedButWithTypeNone) + "\n\nProgram quit.";
            //    MessageBox.Show(msg, appName); logger.WriteLine(msg.Replace("\n", " "));
            //    return;
            //}




            msg = "Patient Name: " + strSet.Patient.FirstName + " " + strSet.Patient.LastName + "\nPatient MR: " + strSet.Patient.Id + "\nStructureSet: " + strSet.Id +


                "\n\nBrain structure found and its volume: \n" + brain.Id + " (" + brain.Volume.ToString("0.00") + "cc)" +


                "\n\n\nPTVs and GTVs found and their volumes (zHDRing and zMDRing will be created for each PTV; zBuff will be created if two zHDRings overlap; zGTVxxopt will be created for each GTV):\n\n" + string.Join("\n", PTV_n_Rings_list.Select(t => t.ToString_PTV_n_GTV_withoutVolume())) +



                (OtherPTVsName.Any() ? "\n\nThe following structure(s) could be mis-named PTVs (No Ring will be created for them):\n" + string.Join(", ", OtherPTVsName) : "") +

                (OtherRings.Any() ? "\n\nThe following structure(s) could be mis-named Rings or Rings without a matching PTVxx (They will be left untouched by this script):\n" + string.Join(", ", OtherRings) : "") +

                ((PTV_n_Rings_list.Any(t => !t.has_both_rings_and_zGTVopt()) || zBrainSub == null || BuffToBeAdded.Any()) ? "\n\n\nThe following structure(s) will be created:\n\n" +
                (zBrainSub == null ? zBrainSubName + "\n" : "") +
                string.Join("\n", PTV_n_Rings_list.Where(t => !t.has_both_rings_and_zGTVopt()).Select(t => t.ToString_Rings_n_zGTVopt_To_Be_Created())) +
                (BuffToBeAdded.Any() ? "\n" + string.Join(" ", BuffToBeAdded.Select(t => t.name).ToList()) : "") : "") +

                "\n\n*note: some zGTVxxopt won't be created if its radius < 1mm." +


                (PTV_n_Rings_list.Any(t => !t.has_no_ring_nor_zGTVopt()) || zBrainSub != null || BuffToBeRecreated.Any() ? "\n\n\nThe following structure(s) will have their SegmentVolume re-assigned:\n\n" +
                (zBrainSub != null ? zBrainSub.ToString_withVolume() + "\n" : "") +
                string.Join("\n", PTV_n_Rings_list.Where(t => !t.has_no_ring_nor_zGTVopt()).Select(t => t.ToString_Existing_Rings_n_zGTVopt())) +
                (BuffToBeRecreated.Any() ? "\n" + string.Join("\n", BuffToBeRecreated.Select(t => strs.Single(s => s.Id == t.name).ToString_withVolume())) : "") : "") +
                
                "\n\nContinue to create/modify zBrain-PTV+05, zHDRingxx, zMDRingxx, zBuffxx, and zGTVxxopt structures?"
                ;

            res = MessageBox.Show(msg, appName + " - summary before modifying structures", MessageBoxButton.OKCancel);
            logger.WriteLine(msg);



            if (res == MessageBoxResult.Cancel)
            {
                logger.WriteLine("User canceled after seeing the summary.");
                return null;
            }




            HDRingList_IDs.Clear(); MDRingList_IDs.Clear();



            zBrainSub = strSet.Get_or_Add_structure(DICOM_type_for_new_str, zBrainSubName);
            zBrainSub.SegmentVolume = Get_HD_SegmentVolume(brain);

            int i_progress = 0;

            foreach (var set_i in PTV_n_Rings_list)
            {
                string suffix = set_i.ixx;
                string curringH = "zHDRing" + suffix;
                string curringM = "zMDRing" + suffix;
                string curzGTV = "zGTV" + suffix + "opt";


                Structure ringH = strSet.Get_or_Add_structure(DICOM_type_for_new_str, curringH);
                ringH.SegmentVolume = strSet.get_Simple(set_i.PTVxx_Id).Margin(5.0f);
                set_i.zHDRingxx_Id = ringH.Id;


                zBrainSub.SegmentVolume = zBrainSub.Sub(ringH.SegmentVolume);


                Structure ringM = strSet.Get_or_Add_structure(DICOM_type_for_new_str, curringM);
                ringM.SegmentVolume = ringH.Margin(5.0f);
                ringM.SegmentVolume = ringM.Sub(ringH.SegmentVolume);
                set_i.zMDRingxx_Id = ringM.Id;


                Structure zGTVopt = strSet.Get_or_Add_structure(DICOM_type_for_new_str, curzGTV);

                double rgtv = Math.Pow(strSet.get_Simple(set_i.GTVxx_Id).Volume * 100 * 3 / (4 * Math.PI), 0.33);
                double rz = Math.Pow(strSet.get_Simple(set_i.GTVxx_Id).Volume * 100 * 3 / (16 * Math.PI), 0.33);
                double mar = Math.Round(rgtv - rz, 1);

                if (rz >= 1)
                {
                    zGTVopt.SegmentVolume = strSet.get_Simple(set_i.GTVxx_Id).Margin(-1.0f * mar);

                    if (zGTVopt.IsEmpty)
                    {
                        strSet.RemoveStructure(zGTVopt);
                    }
                    else
                    {
                        set_i.zGTVxxopt_Id = zGTVopt.Id;
                    }
                }
                else
                {
                    strSet.RemoveStructure(zGTVopt);
                }

                i_progress++;

                if(i_progress % 15 == 0)
                {
                    _app.SaveModifications();

                    var msg3 = "\n    15 PTVs processed and newly added HD/MDRing structures saved ...";

                    Informer.Inform(msg3); await Task.Delay(100);

                    Log3_static.Information($"\n    ---------------------- {msg3} --------------------- ");



                    _app.ClosePatient();

                    var pat = _app.OpenPatientById(patientID);

                    pat.BeginModifications();

                    var cs = pat.Courses.Single(c => c.Id == courseID);

                    cureps = cs.ExternalPlanSetups.Single(p => p.Id == planID);

                    strSet = pat.StructureSets.Single(s => s.Id == cureps.StructureSet.Id);



                    msg3 = $"\n    Re-open patient [{patientID}] Course [{courseID}] Plan [{planID}] and structure set [{strSet.Id}]";

                    Informer.Inform(msg3); await Task.Delay(100);

                    Log3_static.Information($"\n    ---------------------- {msg3} --------------------- ");


                    //foreach (var set_j in PTV_n_Rings_list)
                    //{
                    //    if (!string.IsNullOrEmpty(set_j.PTVxx_Id)) set_j.PTVxx = strSet.get(set_j.PTVxx_Id);

                    //    if (!string.IsNullOrEmpty(set_j.GTVxx_Id)) set_j.GTVxx = strSet.get(set_j.GTVxx_Id);

                    //    if (!string.IsNullOrEmpty(set_j.zHDRingxx_Id)) set_j.zHDRingxx = strSet.get(set_j.zHDRingxx_Id);

                    //    if (!string.IsNullOrEmpty(set_j.zMDRingxx_Id)) set_j.zMDRingxx = strSet.get(set_j.zMDRingxx_Id);

                    //    if (!string.IsNullOrEmpty(set_j.zGTVxxopt_Id)) set_j.zGTVxxopt = strSet.get(set_j.zGTVxxopt_Id);
                    //}

                    zBrainSub = strSet.get(zBrainSubName);

                    s1 = strSet.get(zsn);

                }
            }

            _app.SaveModifications();

            // substract all HRing from MRing.
            foreach (var set_i in PTV_n_Rings_list)
            {
                foreach (string hr in PTV_n_Rings_list.Select(t => t.zHDRingxx_Id))
                {
                    strSet.get_Simple(set_i.zMDRingxx_Id).SegmentVolume = strSet.get_Simple(set_i.zMDRingxx_Id).Sub(strSet.get_Simple(hr).SegmentVolume);
                }
            }

            _app.SaveModifications();

            // substract all PTV from HRing.
            foreach (var set_i in PTV_n_Rings_list)
            {
                foreach (string ptv in PTV_n_Rings_list.Select(t => t.PTVxx_Id))
                {
                    strSet.get_Simple(set_i.zHDRingxx_Id).SegmentVolume = strSet.get_Simple(set_i.zHDRingxx_Id).Sub(strSet.get_Simple(ptv).SegmentVolume);
                }
            }

            _app.SaveModifications();


            // Postcondition: Check if any HD or MD ring is null or empty.
            msg = "";
            //foreach (var set_i in PTV_n_Rings_list)
            //{
            //    if (set_i.zHDRingxx == null || set_i.zHDRingxx.IsEmpty)
            //        msg += $"Newly created zHDRing{set_i.xx:00} is null or empty\n\n";
            //    if (set_i.zMDRingxx == null || set_i.zMDRingxx.IsEmpty)
            //        msg += $"Newly created zMDRing{set_i.xx:00} is null or empty\n\n";
            //}

            //if (msg != "")
            //{
            //    MessageBox.Show(msg + "Please check the above issue. Program quit.", appName);
            //    logger.WriteLine("Error: " + msg, Log_levels.error);
            //    return null;
            //}


            // create zBuffxxyy
            for (int i = 0; i < PTV_n_Rings_list.Count - 1; i++)
            {
                for (int j = i + 1; j < PTV_n_Rings_list.Count; j++)
                {
                    s1.SegmentVolume = strSet.get_Simple(PTV_n_Rings_list[i].PTVxx_Id).Margin(5).And(strSet.get_Simple(PTV_n_Rings_list[j].PTVxx_Id).Margin(5));

                    // substract PTVs with 1mm margin
                    if (s1.Volume > 0)
                    {
                        foreach (string ptv_Id in PTV_n_Rings_list.Select(t => t.PTVxx_Id))
                        {
                            s1.SegmentVolume = s1.Sub(strSet.get_Simple(ptv_Id).Margin(1));
                        }
                    }

                    if (s1.Volume > 0)
                    {
                        string buffName1 = "zBuff" + PTV_n_Rings_list[i].xx.ToString("00") + PTV_n_Rings_list[j].xx.ToString("00");

                        var buff = strSet.Get_or_Add_structure(DICOM_type_for_new_str, buffName1);
                        buff.SegmentVolume = s1.SegmentVolume;
                    }
                }
            }

            _app.SaveModifications();



            var PostSet = strSet.Generate_StructureSetSummary(LogPoint.FinalValues);
            //PostSet.writeLog();


            msg = new StructureInfoSummaryDiff(PreSet, PostSet).ToString();

            MessageBox.Show(msg, appName + " - summary of structure changes");

            var pair_list = new StructureInfoSummaryDiff_ListAll(PreSet, PostSet);
            msg = pair_list.ToString("\n   ");
            logger.WriteLine(msg, level:Log_levels.info);

            //MessageBox.Show("If this list is too long to view, press Alt+Space and then key M, so that you can move around the window by arrow keys. \n\nPress space key to close this information window, or directly close it, in order to proceed.\n\n" + msg, appName + " - pair comparison of all structures before and after");

            


            sucess_Create_OPT_Structures = true;

            return cureps;
            //strSet.RemoveStructure(s1);
        }



        public async Task AutoPlan(ExternalPlanSetup cureps, string MachineID, bool if_jaw_tracking, bool if_stop_before_OPT, bool if_use_existing_beams)
        {

            logger.WriteLine($"if_use_existing_beams:{if_use_existing_beams};\tIf_stop_before_OPT:{if_stop_before_OPT};\tIf_JawTracking:{if_jaw_tracking};\tMachineID:{MachineID};", Log_levels.info);

            if(cureps.StructureSet.Id != strSet.Id)
            {
                throw new Exception($"Selected Plan {cureps.Id} is using a different structure set {cureps.StructureSet.Id} than selected selected structure set {strSet.Id}.");
            }

            if (!PTV_n_Rings_list.Any())
            {
                throw new Exception("No PTV detected yet. You may want to run Scan_n_Check_PTVnGTV() first.");
            }

            if (!sucess_Scan_n_Check_PTVnGTV)
            {
                throw new Exception("PTV scan and check was not successful. You must pass Scan_n_Check_PTVnGTV() with success first.");
            }

            if (!sucess_Create_OPT_Structures)
            {
                throw new Exception("Creating OPT structures was not successful. You must pass Create_OPT_Structures() with success first.");
            }

            int nfractions = 1;
            double Max_RxDose = PTV_n_Rings_list.Max(t => t.RxDose);

            Structure s1 = strSet.Get_or_Create_zTemp_str(zsn);

            if (if_use_existing_beams == false)
            {
                //Delete Current Beams
                cureps.Beams.ToList().ForEach(b => cureps.RemoveBeam(b));

                List<Structure> Imp_OARs = new List<Structure>();

                //foreach (string strn in new string[] {"Brainstem", "OpticChiasm", "OpticNrv_L", "OpticNrv_R" })
                foreach (string strn in Config.Imp_OAR)
                {
                    var match = strSet.get_the_closet_match_allowing_suffix_number(strn);

                    if(match != null) Imp_OARs.Add(match);
                }

                if(Imp_OARs.Count > 0)
                {
                    Informer.Inform("\nThe following important OAR(s) are found:\n" + string.Join("\n", Imp_OARs.Select(t=> t.Id)) + "\nIsocenter will be placed on the nearest PTV to them if the distance is < 0.5cm\n");
                }

                await Task.Delay(100);

                //Imp_OARs.AddRange(strs.Where(x => x.Id.ToLower().StartsWith("opticchiasm")).ToList());
                //Imp_OARs.AddRange(strs.Where(x => x.Id.ToLower().StartsWith("opticnrv")).ToList());
                //Imp_OARs.AddRange(strs.Where(x => x.Id.ToLower().StartsWith("brainstem")).ToList());

                //Imp_OARs.AddRange(strs.Where(x => x.Id.Match_Std_TitleCase().StartsWith("OpticChiasm")).ToList());
                //Imp_OARs.AddRange(strs.Where(x => x.Id.Match_Std_TitleCase().StartsWith("OpticNrv")).ToList());
                //Imp_OARs.AddRange(strs.Where(x => x.Id.Match_Std_TitleCase().StartsWith("Brainstem")).ToList());


                Point3D center;
                //find center of targets
                if (Max_RxDose > 0)
                {
                    center = PTV_n_Rings_list.Where(t => t.RxDose > 0).Select(t => strSet.get_Simple(t.PTVxx_Id)).ToList().FindGeometricCenter();
                }
                else
                {
                    center = PTV_n_Rings_list.Select(t => strSet.get_Simple(t.PTVxx_Id)).ToList().FindGeometricCenter();
                }

                _app.SaveModifications();


                Informer.Inform("Locating Isocenter ..."); await Task.Delay(100);
                //Get information on overlaps of Importaint OARs with PTVs
                List<OverlapStructuresInfo> ovlps = strSet.GetOverlapStructuresInfo(PTV_n_Rings_list.Where(t => t.RxDose > 0).Select(t => strSet.get_Simple(t.PTVxx_Id)).ToList(), Imp_OARs);

                _app.SaveModifications();


                var ovlps_lt_05 = ovlps.Where(x => x.Distance_cm <= Config.Imp_OAR_PTV_distanceInCM).OrderBy(x => x.Distance_cm);

                if (ovlps_lt_05.Any())
                {
                    msg = "";
                    foreach (OverlapStructuresInfo osi in ovlps_lt_05)
                    {
                        if(osi.OverlapFracRelStruct2>0 && osi.Distance_cm == 0)
                        {
                            Informer.Inform($"{osi.PTV} overlaps with {osi.OAR}, overlapping {osi.OverlapFracRelStruct2.ToString("0.00")}% of it.\n");
                        }
                        else
                        {
                            Informer.Inform($"{osi.PTV} is within {osi.Distance_cm.ToString("F2")}cm of {osi.OAR}.\n");
                        }
                    }

                    Structure closest_Imp_OAR = strs.Single(t => t.Id == ovlps_lt_05.First().PTV);

                    Informer.Inform($"* Isocenter will be placed in the middle of {closest_Imp_OAR.Id}");

                    VVector vv = closest_Imp_OAR.CenterPoint;

                    center = new Point3D(Math.Round(vv.x), Math.Round(vv.y), Math.Round(vv.z));

                }
                else
                {
                    Informer.Inform($"* No PTVs are abutting important OAR: [{String.Join(", ", Imp_OARs.Select(t => t.Id))}]. " +
                        "\nisocenter will be placed at center of bounds of all PTVs with non-zero Rx dose. ");
                }


                VVector isocenter = new VVector(center.X, center.Y, center.Z);

                if (Max_RxDose > 0)
                {
                    s1.SegmentVolume = strSet.get_Simple(PTV_n_Rings_list.First(t => t.RxDose > 0).PTVxx_Id).SegmentVolume;

                    foreach (Structure ptv in PTV_n_Rings_list.Where(t => t.RxDose > 0).Select(t => strSet.get_Simple(t.PTVxx_Id)))
                    {
                        s1.SegmentVolume = s1.Or(ptv);
                    }
                }
                else
                {
                    s1.SegmentVolume = strSet.get_Simple(PTV_n_Rings_list.First().PTVxx_Id).SegmentVolume;
                    foreach (Structure ptv in PTV_n_Rings_list.Select(t => strSet.get_Simple(t.PTVxx_Id)))
                    {
                        s1.SegmentVolume = s1.Or(ptv);
                    }
                }

                Informer.Inform("\nAdding Beams ..."); await Task.Delay(100);
                //Get a vector to the bounding box corner  from the center 
                Point3D tp = new Point3D(s1.MeshGeometry.Bounds.X, s1.MeshGeometry.Bounds.Y, s1.MeshGeometry.Bounds.Z);
                tp = tp.FromTo(center);

                //ExternalBeamMachineParameters ebmp = new ExternalBeamMachineParameters(MachineID, "6X", 600, "ARC", null);
                //ExternalBeamMachineParameters ebmp = new ExternalBeamMachineParameters(MachineID, "6X", 1200, "ARC", "FFF");
                ExternalBeamMachineParameters ebmp = Parse_config.Create_ebmp_from_config(MachineID, Config.MachineParameters);

                List<Point3D> PTVCenters = new List<Point3D>();
                if (Max_RxDose > 0)
                {
                    //get Point3D list of PTV centers 
                    foreach (Structure s in PTV_n_Rings_list.Where(t => t.RxDose > 0).Select(t => strSet.get_Simple(t.PTVxx_Id)))
                    {
                        PTVCenters.Add(center.FromTo(s.CenterPoint.VVectorToPoint3D()));
                    }
                }
                else
                {
                    foreach (Structure s in PTV_n_Rings_list.Select(t => strSet.get_Simple(t.PTVxx_Id)))
                    {
                        PTVCenters.Add(center.FromTo(s.CenterPoint.VVectorToPoint3D()));
                    }
                }

                //cureps.Add_SRS_Beam(tableangle: 0, tp, ebmp, 179, 181, s1, "CCW", isocenter);
                //// There seems a bug in esapi, 315 becomes 45 and 45 becomes 315.
                //cureps.Add_SRS_Beam(tableangle: 45, tp, ebmp, 181, 30, s1, "CW_T315", isocenter);
                //cureps.Add_SRS_Beam(tableangle: 315, tp, ebmp, 330, 179, s1, "CW_T045", isocenter);

                //cureps.Add_SRS_Beam(tableangle: 0, PTVCenters, ebmp, 179, 181, "CCW", isocenter);
                //cureps.Add_SRS_Beam(tableangle: 45, PTVCenters, ebmp, 181, 15, "CW_T315", isocenter);
                //cureps.Add_SRS_Beam(tableangle: 315, PTVCenters, ebmp, 345, 179, "CW_T045", isocenter);

                cureps.Create_beams_from_config(Config.BeamsParameters, PTVCenters, isocenter, ebmp);
                cureps.Create_SetupBeams_from_config(Config.SetupBeamsParameters, isocenter, ebmp);


            } // if use existing beams
            else
            {
                Informer.Inform("\nUse existing Beams.");
                await Task.Delay(100);
            }


            _app.SaveModifications();


            if(Max_RxDose == 0)
            {
                msg = "\nAll target Rx Doses are 0. Program stopped here.\n\nOPT structures, beams, and calculation models are set.\nOPT objectives, optimization, and dose calculation are left undone.";
                Informer.Inform(msg); await Task.Delay(100);

                logger.WriteLine(msg, Log_levels.info);

                return;
            }
            
            cureps.SetPrescription(nfractions, new DoseValue(Max_RxDose / nfractions, "Gy"), 1);

            Informer.Inform("\nAdding optimization objectives ..."); await Task.Delay(100);

            foreach (var obj in cureps.OptimizationSetup.Objectives) { cureps.OptimizationSetup.RemoveObjective(obj); }

            OptimizationObjectiveOperator oLow = OptimizationObjectiveOperator.Lower;
            OptimizationObjectiveOperator oUpp = OptimizationObjectiveOperator.Upper;

            foreach (var set_i in PTV_n_Rings_list)
            {
                Log3_static.Information($" --- Set {set_i.ixx} PTV: [{set_i.PTVxx_Id}] [{set_i.vol_PTV}cc] [{set_i.RxDose}Gy]");

                if (set_i.RxDose <= 0) continue;

                //cureps.OptimizationSetup.AddPointObjective(set_i.PTVxx, oLow, 
                //    new DoseValue(set_i.RxDose * Config.PTV_lower_limit_scale_to_Rx, "Gy"),
                //    volume: 100, 
                //    priority: Config.PTV_lower_limit_priority);

                //cureps.OptimizationSetup.AddPointObjective(set_i.PTVxx, oUpp, 
                //    new DoseValue(set_i.RxDose * Config.PTV_upper_limit_scale_to_Rx, "Gy"),
                //    volume: 0,
                //    priority: Config.PTV_upper_limit_priority);

                Parse_config.parse_n_add(cureps, strSet.get_Simple(set_i.PTVxx_Id), Config.PTV_objectives, set_i.RxDose);


                if (set_i.zGTVxxopt_Id != null)
                {
                    //cureps.OptimizationSetup.AddPointObjective(set_i.zGTVxxopt, oLow, new DoseValue(set_i.RxDose * 1.08, "Gy"), 50, 50);

                    Parse_config.parse_n_add(cureps, strSet.get_Simple(set_i.zGTVxxopt_Id), Config.zGTVopt_objectives, set_i.RxDose);
                }

                //cureps.OptimizationSetup.AddPointObjective(set_i.zHDRingxx, oUpp, new DoseValue(set_i.RxDose, "Gy"), 2, 80);
                //cureps.OptimizationSetup.AddPointObjective(set_i.zHDRingxx, oUpp, new DoseValue(set_i.RxDose * 0.5, "Gy"), 70, 100);

                Parse_config.parse_n_add(cureps, strSet.get_Simple(set_i.zHDRingxx_Id), Config.zHDRing_objectives, set_i.RxDose);

                //cureps.OptimizationSetup.AddPointObjective(set_i.zMDRingxx, oUpp, new DoseValue(set_i.RxDose * 0.5, "Gy"), 0, Config.zMDRing_upper_limit_priority);

                Parse_config.parse_n_add(cureps, strSet.get_Simple(set_i.zMDRingxx_Id), Config.zMDRing_objectives, set_i.RxDose);

            }


            //cureps.OptimizationSetup.AddPointObjective(zBrainSub, oUpp, new DoseValue(Max_RxDose * 0.5, "Gy"), 0, 120);
            //cureps.OptimizationSetup.AddPointObjective(zBrainSub, oUpp, new DoseValue(Max_RxDose * 0.25, "Gy"), 3, 50);
            Parse_config.parse_n_add(cureps, zBrainSub, Config.zBrainSubPTV_objectives, Max_RxDose);




            foreach (zBuffxxyy buff1 in BuffToBeAdded.Union(BuffToBeRecreated))
            {
                double buff_Rx = Math.Max(
                    PTV_n_Rings_list.Single(t => t.ixx == buff1.ixx).RxDose,
                    PTV_n_Rings_list.Single(t => t.ixx == buff1.iyy).RxDose);

                if (buff_Rx <= 0) continue;

                //cureps.OptimizationSetup.AddPointObjective(strSet.get(buff1), oUpp, new DoseValue(buff_Rx * 0.9, "Gy"), 20, 50);
                Parse_config.parse_n_add(cureps, strSet.get(buff1.name), Config.zBuff_objectives, buff_Rx);
    
            }


            //var Orbit_L = strs.FirstOrDefault(t => t.Id.ToUpper() == "Orbit_L".ToUpper());
            //if (Orbit_L != null)
            //{
            //    if (Orbit_L.IsEmpty)
            //    {
            //        Informer.Inform("\nWarning: Orbit_L exist in structure set, but it is empty."); await Task.Delay(100);
            //    }
            //    else
            //    {
            //        cureps.OptimizationSetup.AddPointObjective(Orbit_L, oUpp, new DoseValue(5, "Gy"), 0, 50);
            //    }
            //}

            //var Orbit_R = strs.FirstOrDefault(t => t.Id.ToUpper() == "Orbit_R".ToUpper());
            //if (Orbit_R != null)
            //{
            //    if (Orbit_R.IsEmpty)
            //    {
            //        Informer.Inform("\nWarning: Orbit_R exist in structure set, but it is empty."); await Task.Delay(100);
            //    }
            //    else
            //    {
            //        cureps.OptimizationSetup.AddPointObjective(Orbit_R, oUpp, new DoseValue(5, "Gy"), 0, 50);
            //    }
            //}

            cureps.parse_n_add_OAR_objective(Config.OAR_objectives);

            cureps.Add_NormalTissueObjective_from_config(Config.NormalTissueObjective);

            msg = $"Optimization objectives saved.";
            Informer.Inform(msg); await Task.Delay(100); logger.WriteLine(msg, Log_levels.info);


            if (MachineID != "UM_TB3") cureps.OptimizationSetup.UseJawTracking = if_jaw_tracking;


            //Informer.Inform($"Remove temporary structure: {s1.Id}");
            await Task.Delay(100);
            strSet.RemoveStructure(s1);


            _app.SaveModifications();


            try
            {
                //cureps.SetCalculationModel(CalculationType.PhotonIMRTOptimization, Config.PhotonIMRTOptimization);

                cureps.SetCalculationModel(CalculationType.PhotonVMATOptimization, Config.PhotonVMATOptimization);
                cureps.SetCalculationModel(CalculationType.PhotonVolumeDose, Config.PhotonVolumeDose);

                cureps.SetCalculationOption_fromConfig(Config.PhotonVMATOptimization, Config.PhotonVMATOptimization_Options);
                cureps.SetCalculationOption_fromConfig(Config.PhotonVolumeDose, Config.PhotonVolumeDose_Options);
            }
            catch (Exception e)
            {
                var msg_models = $"Error happened when setting up Optimization or Calculation models: {e.Message};\n\nOptimization objectives has been setup and saved.";
                MessageBox.Show(msg_models);
                logger.WriteLine(msg_models, Log_levels.info);
                return;
            }


            if (true) // display information about calculation models
            {
                var mods = cureps.GetModelsForCalculationType(CalculationType.PhotonVMATOptimization);
                var mods2 = cureps.GetModelsForCalculationType(CalculationType.PhotonVolumeDose);

                Console.WriteLine($"\n\nCalculationType.PhotonVMATOptimization Options:");
                mods.ToList().ForEach(t => Console.WriteLine(t));

                Console.WriteLine($"\n\nCalculationType.PhotonVolumeDose Options:");
                mods2.ToList().ForEach(t => Console.WriteLine(t));

                Console.WriteLine($"\n\nPRO_15151 Options:");
                cureps.GetCalculationOptions("PRO_15151").ToList().ForEach(t => Console.WriteLine($"{t.Key}\t{t.Value}"));

                Console.WriteLine($"\n\nPO_160100 Options:");
                cureps.GetCalculationOptions("PO_160100").ToList().ForEach(t => Console.WriteLine($"{t.Key}\t{t.Value}"));

                Console.WriteLine($"\n\nAAA_160100 Options:");
                cureps.GetCalculationOptions("AAA_160100").ToList().ForEach(t => Console.WriteLine($"{t.Key}\t{t.Value}"));

                Console.WriteLine($"\n\nPO_15605 Options:");
                cureps.GetCalculationOptions("PO_15605").ToList().ForEach(t => Console.WriteLine($"{t.Key}\t{t.Value}"));

                Console.WriteLine($"\n\nAAA_15605 Options:");
                cureps.GetCalculationOptions("AAA_15605").ToList().ForEach(t => Console.WriteLine($"{t.Key}\t{t.Value}"));
            }

            _app.SaveModifications();



            if (if_stop_before_OPT)
            {
                Informer.Inform("\nStop before optimization as commanded.");
                await Task.Delay(100);
                sucess_AutoPlan_SRS = true;
                return;
            }


            Informer.Inform("\nStarting Optimization ...");
            Informer.Inform($"This will take about 10 minutes; please check back around {DateTime.Now.AddMinutes(10).ToString("hh:mm:ss tt")}");
            await Task.Delay(100);

            Stopwatch sw = new Stopwatch();
            OptimizerResult optresult = null;

            //var msgs = cureps.Beams.First().CalculationLogs.FirstOrDefault();
            //.SingleOrDefault(calcLog => calcLog.Category == @"VMAT Optimization").MessageLines;

            try // Optimization
            {
                sw.Start();
                OptimizationOptionsVMAT opt_VMAT3 = new OptimizationOptionsVMAT(OptimizationIntermediateDoseOption.UseIntermediateDose, "");
                optresult = cureps.OptimizeVMAT(opt_VMAT3);
                //optresult = cureps.OptimizeVMAT();
                //optresult = cureps.Optimize();
                sw.Stop();
            }
            catch (Exception e)
            {
                MessageBox.Show($"Error: Optimization failed due to the following error\n\n {e} \n\nYou may want to manually correct this error and try again in Eclipse ExternalBeamPlanning.\n\n", appName);
                return;
            }

            //msgs = cureps.Beams.First().CalculationLogs.FirstOrDefault(); //.SingleOrDefault(calcLog => calcLog.Category == @"VMAT Optimization").MessageLines;


            if (optresult.Success == false)
            {
                Informer.Inform("Error: Optimization failed."); await Task.Delay(100);
                MessageBox.Show("Error: Optimization failed. All optimization objectives have been setup. Please try to run optimization manually from Eclipse. You may be able to fix the cause of the problem there.", appName);
                return;
            }

            if (optresult.StructureDVHs == null || optresult.StructureDVHs.Count() == 0)
            {
                MessageBox.Show("Error: Optimization result has no StructureDVHs. All optimization objectives have been setup. Please try to run optimization manually from Eclipse. You may be able to fix the cause of the problem there.", appName);
                return;
            }

            msg = "\nOptimization finished successfully. Print summary. TimeElapsed: " + sw.Elapsed.ToString("hh\\:mm\\:ss");
            Informer.Inform(msg); logger.WriteLine(msg, Log_levels.info);

            _app.SaveModifications();

            Informer.Inform("\nStarting Dose Calculation ...");
            Informer.Inform("This will take about 5 minutes; please check back around " + DateTime.Now.AddMinutes(5).ToString("hh:mm:ss tt"));
            await Task.Delay(100);

            try // Dose Calculation
            {
                sw.Restart();
                CalculationResult calcresult = cureps.CalculateDose();
                sw.Stop();
            }
            catch (Exception e)
            {
                Informer.Inform("Error: Dose calculation failed."); await Task.Delay(100);

                MessageBox.Show($"Error: Dose calculation failed due to the following error\n\n {e} \n\nYou can manually correct this error and manually try dose calculation again in Eclipse ExternalBeamPlanning.\n\n", appName);
                return;
            }


            msg = "\nDose Calculation finished successfully. Print summary. TimeElapsed: " + sw.Elapsed.ToString("hh\\:mm\\:ss");
            Informer.Inform(msg); logger.WriteLine(msg, Log_levels.info);
            await Task.Delay(100);

            sucess_AutoPlan_SRS = true;

            _app.SaveModifications();
        }
    }


    public static partial class Esapi_exts_SRS_Auto_Structures
    {

        public static Structure get_the_closet_match_allowing_suffix_number(this StructureSet strS, string strName)
        {
            var matches = strS.Structures.Where(x => Regex.Replace(x.Id, @"\d$", "").Match_Std_TitleCase() == strName.Match_Std_TitleCase()).ToList();

            if (matches.Count > 1)
            {
                Informer.Inform($"\nWarning!!! {strName} has {matches.Count} matches in this structure set: [{string.Join(", ", matches.Select(t => t.Id))}]; none will be used in this script when considering isocenter location;");
            }

            if(matches.Count == 0)
            {
                Informer.Inform($"\nWarning!!! No {strName} is found in this structure set;");
            }

            return matches.Count == 1 ? matches.Single() : null;
        }
    }
   
}

