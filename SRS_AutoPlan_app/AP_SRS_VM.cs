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

using GalaSoft.MvvmLight;
using GalaSoft.MvvmLight.Command;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Text;
using System.Threading.Tasks;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;
using OutcomesStatsLibrary;
using SRS_AutoPlan;
using Lib2;
using System.Text.RegularExpressions;
using System.Windows;
using Lib3_ESAPI;
using AP_lib;
using Logger3_namespace;
using System.Security.Cryptography;
using System.Windows.Interop;
using Log_levels = AP_lib.Log_levels;

namespace AutoPlan_VMs
{
    public class AP_SRS_VM : ViewModelBase
    {
        private VMS.TPS.Common.Model.API.Application _app;
        public Patient _patient;
        private StructureSet curstructset;

        private IEnumerable<PatientSummary> _allPatientSummaries;
        private SmartSearch _smartSearch;

        public AP_SRS_VM(VMS.TPS.Common.Model.API.Application app, constraint[] _directive_cons)
            : this(app)
        {
            _directive_cons.OrderBy(t => t.StructureID).ToList().ForEach(t => directive_cons.Add(t));
        }

        public AP_SRS_VM(VMS.TPS.Common.Model.API.Application app, logger2 logger, string appName)
           : this(app)
        {
            this.logger = logger;
            this.AppName = appName;
        }

        public AP_SRS_VM(VMS.TPS.Common.Model.API.Application app)
        {
            OpenPatientCommand = new RelayCommand(OpenPatient);
            Select_Duplicate_Check_StructureSet_Command = new RelayCommand(Select_Duplicate_Check_StructureSet);
            RunScriptCommand = new RelayCommand(RunScript);
            ExitCommand = new RelayCommand(Close_window);


            _app = app;
            LoadPatientSummaries();
        }

        logger2 logger;

        string AppName;
        
        StructureSet StrS_toBeUsed;

        public List<constraint> directive_cons { get; set; } = new List<constraint> { };
        
        public ObservableCollection<constraint> Target_cons { get; set; } = new ObservableCollection<constraint> { };
        public ObservableCollection<PTV_n_Rings> PTV_n_Rings_list { get; set; } = new ObservableCollection<PTV_n_Rings> { };

        SRS_Auto_Structures srs_auto_str;

        
        //public List<PTV_n_Rings> _PTV_n_Rings_list = new List<PTV_n_Rings>();
        //public List<PTV_n_Rings> PTV_n_Rings_list
        //{
        //    get { return _PTV_n_Rings_list; }
        //    set { Set(ref _PTV_n_Rings_list, value); }
        //}

        public event EventHandler Exit_from_VM;

        public ICommand OpenPatientCommand { get; private set; }
        public ICommand Select_Duplicate_Check_StructureSet_Command { get; private set; }
        public ICommand RunScriptCommand { get; private set; }
        public ICommand ExitCommand { get; private set; }

        private string _patientId;
        public string PatientId
        {
            get { return _patientId; }
            set { Set(ref _patientId, value); }
        }

        private string _MachineID;
        //private string _MachineID = "BR1";
        public string MachineID
        {
            get { return _MachineID; }
            set { Set(ref _MachineID, value); }
        }

        private IEnumerable<PatientSummary> _patientMatches;
        public IEnumerable<PatientSummary> PatientMatches
        {
            get { return _patientMatches; }
            set { Set(ref _patientMatches, value); }
        }

        private IEnumerable<PlanningItemViewModel> _planningItems;
        public IEnumerable<PlanningItemViewModel> PlanningItems
        {
            get { return _planningItems; }
            private set { Set(ref _planningItems, value); }
        }

        private PlanningItemViewModel _selectedPlanSetup;
        public PlanningItemViewModel SelectedPlanSetup
        {
            get { return _selectedPlanSetup; }
            set { Set(ref _selectedPlanSetup, value); }
        }


        private bool _if_use_intermediate_dose = true;
        public bool if_use_intermediate_dose
        {
            get { return _if_use_intermediate_dose; }
            set { Set(ref _if_use_intermediate_dose, value); }
        }

        private bool _if_use_existing_beams = false;
        public bool if_use_existing_beams
        {
            get { return _if_use_existing_beams; }
            set { Set(ref _if_use_existing_beams, value); }
        }

        private bool _if_stop_before_OPT = false;
        public bool if_stop_before_OPT
        {
            get { return _if_stop_before_OPT; }
            set { Set(ref _if_stop_before_OPT, value); }
        }

        private bool _if_add_structures_only = false;
        public bool if_add_structures_only
        {
            get { return _if_add_structures_only; }
            set { Set(ref _if_add_structures_only, value); }
        }

        private bool _if_4_beams = false;
        public bool if_4_beams
        {
            get { return _if_4_beams; }
            set { Set(ref _if_4_beams, value); }
        }

        private bool _if_jaw_tracking = true;
        public bool if_jaw_tracking
        {
            get { return _if_jaw_tracking; }
            set { Set(ref _if_jaw_tracking, value); }
        }

        private bool _is_RunScript_enabled = false;
        public bool is_RunScript_enabled
        {
            get { return _is_RunScript_enabled; }
            set { Set(ref _is_RunScript_enabled, value); }
        }

        private bool _is_PatientSelect_enabled = true;
        public bool is_PatientSelect_enabled
        {
            get { return _is_PatientSelect_enabled; }
            set { Set(ref _is_PatientSelect_enabled, value); }
        }

        private bool _is_StrSetSelect_enabled = true;
        public bool is_StrSetSelect_enabled
        {
            get { return _is_StrSetSelect_enabled; }
            set { Set(ref _is_StrSetSelect_enabled, value); }
        }

        private bool _is_CheckStrS_enabled = true;
        public bool is_CheckStrS_enabled
        {
            get { return _is_CheckStrS_enabled; }
            set { Set(ref _is_CheckStrS_enabled, value); }
        }

        Visibility _Visi_strS_btn = Visibility.Hidden;
        public Visibility Visi_strS_btn
        {
            get { return _Visi_strS_btn; }
            set { Set(ref _Visi_strS_btn, value); }
        }

        private string _NewStructureSet = "";
        public string NewStructureSet
        {
            get { return _NewStructureSet; }
            set { Set(ref _NewStructureSet, value); }
        }

        private string _btn_content_strS = "";
        public string btn_content_strS
        {
            get { return _btn_content_strS; }
            set { Set(ref _btn_content_strS, value); }
        }

        private string _btn_content_Cancel_or_Close = "Cancel";
        public string btn_content_Cancel_or_Close
        {
            get { return _btn_content_Cancel_or_Close; }
            set { Set(ref _btn_content_Cancel_or_Close, value); }
        }

        public string actual_strS = "";

        private string _Combobox_SelectedStrS = "";
        public string Combobox_SelectedStrS
        {
            get { return _Combobox_SelectedStrS; }
            set
            {

                Set(ref _Combobox_SelectedStrS, value);

                clear_all_errors_msg();
                hint_select_strS = "";
                Courses_in_patient.Clear();
                Target_cons.Clear();
                actual_strS = "";

                if (string.IsNullOrEmpty(value))
                {
                    Visi_strS_btn = Visibility.Hidden;
                    return;
                }

                if (value.StartsWith(dup_indent))
                {
                    actual_strS = value.Substring(dup_indent.Length);
                    NewStructureSet = "AP_" + actual_strS;
                    btn_content_strS = "Copy and Check Structure Set";
                }
                else
                {
                    actual_strS = value;
                    NewStructureSet = value;
                    btn_content_strS = "Check Structure Set";
                }

                Visi_strS_btn = Visibility.Visible;

                //var curstructset_strnames = _patient.StructureSets.Single(t => t.Id == actual_strS).Structures.Select(t => t.Id).ToList();

                //curstructset_strnames.Where(t => Regex.Match(t, "^PTV\\d\\d$").Success).ToList()
                //    .ForEach(t => Target_cons.Add(new constraint() { StructureID = t, limit = 15 }));


              
                SelectedPlanSetup = null;

            }
        }

        void Select_or_Duplicate_StructureSet()
        {
            error_msg_strS = "";

            if (string.IsNullOrEmpty(actual_strS))
            {
                error_msg_strS = "Please choose a StructureSet to run AutoPlan on\n"; return;
            }

            if (NewStructureSet.Length > 16) { error_msg_strS = "New StructureSet ID is longer than max(16) characters\n"; return; }


            if (NewStructureSet.ToUpper() != Combobox_SelectedStrS.ToUpper() && _patient.StructureSets.Any(t=> t.Id.ToUpper() == NewStructureSet.ToUpper()))
            {
                error_msg_strS = "The typed-in new StructureSet ID already existed\n"; return;
            }

            // Duplicate structure Set if needed.
            if (actual_strS != NewStructureSet)
            {

                StrS_toBeUsed = _patient.Copy_a_StructureSet(actual_strS, NewStructureSet);
                
                _app.SaveModifications();
                logger.WriteLine($"Duplicate structureset [{actual_strS}] in Patient: [{_patient.Id}] into StructureSet: [{NewStructureSet}];", Log_levels.info);

            }
            else
            {
                try
                {
                    StrS_toBeUsed = _patient.StructureSets.Single(ss => ss.Id == actual_strS);

                    string msg = string.Format($"\nUse existing StructureSet [{actual_strS}]");

                    Informer.Inform(msg);

                    Log3_static.Information(msg + "--- logger3_static");

                }
                catch (System.InvalidOperationException)
                {
                    string msg = $"The Structure Sets does not contain Exactly One structure set named: [{actual_strS}]." +
                        $"\n\nPlease create this set if it is missing, or rename some sets if there are duplicates.";

                    Log3_static.Information(msg + "--- logger3_static");

                    throw new Exception(msg);
                }

            }

        }


        private async void Select_Duplicate_Check_StructureSet()
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;

                _patient.BeginModifications();

                Select_or_Duplicate_StructureSet();
                await Task.Delay(10);

                if (error_msg_strS == "" && StrS_toBeUsed != null)
                {
                    Informer.Inform("Checking structure set ...");
                    logger.WriteLine($"Start checking Structure Set {StrS_toBeUsed.Id}", Log_levels.info);

                    await Task.Delay(10);

                    srs_auto_str = new SRS_Auto_Structures(_app, StrS_toBeUsed, logger, AppName, PatientId);

                    await srs_auto_str.Scan_n_Check_PTVnGTV(if_require_approval: actual_strS == NewStructureSet);

                    if (!srs_auto_str.sucess_Scan_n_Check_PTVnGTV)
                    {
                        Close_window();
                        return;
                    }

                    srs_auto_str.PTV_n_Rings_list.ForEach(
                        t => {

                            PTV_n_Rings_list.Add(t);

                            //Log3_static.Information($" --- Set {t.ixx} PTV: [{t.PTVxx_Id}] [{t.vol_PTV}cc] [{t.RxDose}Gy]");
                        }
                    );

                    Informer.Inform($"Structure Set {StrS_toBeUsed.Id} meet all requirements.\n"); await Task.Delay(100);
                    logger.WriteLine($"Patient [{_patient.Id}] Structure Set {StrS_toBeUsed.Id} meet all requirements.\n", Log_levels.info);


                    is_RunScript_enabled = true;
                    is_CheckStrS_enabled = false;
                    is_PatientSelect_enabled = false;
                    is_StrSetSelect_enabled = false;

                    PlanningItems.Where(p => p.CourseId.StartsWith("$")).Select(p => p.CourseId).Distinct().ToList().ForEach(c => Courses_in_patient.Add(c));
                    Courses_in_patient.Insert(0, hint_create_new_Course);
                }
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }


        private string _selectedCourse = "";
        public string SelectedCourse
        {
            get { return _selectedCourse; }
            set
            {
                SelectedPlan = "";
                Plans_in_course.Clear();
                //PlanningItems.Where(p => p.CourseId == value && p.PlanningItem.StructureSet.Id == actual_strS)
                PlanningItems.Where(p => p.CourseId == value && p.PlanningItem != null && p.Id.StartsWith("$") && p.PlanningItem.StructureSet.Id == StrS_toBeUsed.Id)
                    .Select(p => p.Id).ToList().ForEach(c => Plans_in_course.Add(c));
                Plans_in_course.Insert(0, hint_create_new_Plan);
                Set(ref _selectedCourse, value);
            }
        }

        private string _selectedPlan = "";
        public string SelectedPlan
        {
            get { return _selectedPlan; }
            set
            {
                Set(ref _selectedPlan, value);

                if (combobox_CourseSelected != hint_create_new_Course && combobox_PlanSelected != hint_create_new_Plan && !string.IsNullOrEmpty(value) && value != hint_create_new_Plan)
                {
                    var plan = PlanningItems.Single(p => p.Course.Id == SelectedCourse && p.Id == value).PlanningItem;

                    if (plan.StructureSet.Id != NewStructureSet)
                    {
                        error_msg_cs_pl += $"Selected plan has a different structureSet [{plan.StructureSet.Id}] than specified [{NewStructureSet}]. Please create a new plan or change the structureSet selected above.\n";
                    }
                    else
                    {
                        error_msg_cs_pl = "";
                    }
                }
            }
        }

        private string _combobox_CourseSelected = "";
        public string combobox_CourseSelected
        {
            get { return _combobox_CourseSelected; }
            set { Set(ref _combobox_CourseSelected, value); }
        }

        private string _combobox_PlanSelected = "";
        public string combobox_PlanSelected
        {
            get { return _combobox_PlanSelected; }
            set
            {
                Set(ref _combobox_PlanSelected, value);
            }
        }


        public void UpdatePatientMatches(string searchText)
        {
            PatientMatches = _smartSearch.GetMatches(searchText);
        }

        protected virtual void Close_window()
        {
            Exit_from_VM?.Invoke(this, EventArgs.Empty);
        }


        public ObservableCollection<string> StructureSets_in_patient { get; set; } = new ObservableCollection<string>();

        public ObservableCollection<string> strs_in_curstrset { get; set; } = new ObservableCollection<string>();

        public ObservableCollection<string> Courses_in_patient { get; set; } = new ObservableCollection<string>();

        public ObservableCollection<string> Plans_in_course { get; set; } = new ObservableCollection<string>();



        public void OpenPatient()
        {
            _app.ClosePatient();   // Close previous patient, if any

            if (string.IsNullOrEmpty(PatientId))
            {
                error_msg_pat = "Please open a patient first.";
                return;
            }

            _patient = _app.OpenPatientById(PatientId);

            if (_patient == null)
            {
                logger.WriteLine($"Failed in opening patient {PatientId}", Log_levels.info);

                error_msg_pat = string.Format("Cannot open patient {0}", PatientId);
                return;
            }

            logger.WriteLine($"Opened patient {PatientId}", Log_levels.info);


            if (!_patient.StructureSets.Any()) { error_msg_strS = "There is no structureSet for this patient"; return; }

            StructureSets_in_patient.Clear();

            foreach (StructureSet strS in _patient.StructureSets)
            {
                //if (true && !strS.Id.StartsWith("AP_"))
                if (true)
                {
                    StructureSets_in_patient.Add(strS.Id);
                    StructureSets_in_patient.Add(dup_indent + strS.Id);
                }
            }

            PlanningItems = CreatePlanningItems();

            hint_select_strS = text_hint_select_strS;

        }

        private void LoadPatientSummaries()
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                _allPatientSummaries = _app.PatientSummaries.ToArray();
                _smartSearch = new SmartSearch(_allPatientSummaries);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        public string dup_indent = " ---> duplicate ";


        private string _hint_select_strS = "";
        public string hint_select_strS
        {
            get { return _hint_select_strS; }
            set { Set(ref _hint_select_strS, value); }
        }

        public string text_hint_select_strS = "<-- Please select or duplicate a StructureSet";
        public string hint_create_new_Course = "create new course";
        public string hint_create_new_Plan = "create new plan";


       

        private double _RxDose;
        public double RxDose { get { return _RxDose; } set { Set(ref _RxDose, value); } }

        private int _Nf = 35;
        public int Nf { get { return _Nf; } set { Set(ref _Nf, value); } }


        private IEnumerable<PlanningItemViewModel> CreatePlanningItems()
        {
            // Convert to a List so that the PlanningItems are created immediately;
            // otherwise, there will be problems with listening to PropertyChanged
            return _patient.GetPlanningItems()
                .Select(p => new PlanningItemViewModel(p.Item1, p.Item2)).ToList();
        }



        private string _error_msg = "";
        public string error_msg { get { return _error_msg; } set { Set(ref _error_msg, value); } }

        private string _error_msg_pat = "";
        public string error_msg_pat { get { return _error_msg_pat; } set { Set(ref _error_msg_pat, value); } }

        private string _error_msg_cs_pl = "";
        public string error_msg_cs_pl { get { return _error_msg_cs_pl; } set { Set(ref _error_msg_cs_pl, value); } }

        private string _error_msg_strS = "";
        public string error_msg_strS { get { return _error_msg_strS; } set { Set(ref _error_msg_strS, value); } }


        public bool if_start_AP = false;


        private void check_if_all_info_provided()
        {
            clear_all_errors_msg();

            if (_patient == null)
            {
                error_msg_pat = "Please open one patient first\n"; return;
            }
            
            if (combobox_CourseSelected == hint_create_new_Course && Courses_in_patient.Select(s => s.ToUpper()).Contains(SelectedCourse.ToUpper()) && SelectedCourse != hint_create_new_Course)
            {
                error_msg_cs_pl = "The typed-in new CourseID already existed in this patient. Please select it from dropdown list.\n"; return;
            }

            if (combobox_PlanSelected == hint_create_new_Plan && PlanningItems.Any(t => t.Id.ToUpper() == SelectedPlan.ToUpper()) && SelectedPlan != hint_create_new_Plan)
            {
                error_msg_cs_pl = "The typed-in new PlanID already existed in this Course. Please select it from dropdown list. (If you don't see the existing plan in the list, it is likely due to it's using a different structure set.)\n"; return;
            }

            if (string.IsNullOrEmpty(SelectedCourse)) error_msg_cs_pl += "Please select an existing Course or create a new Course\n";
            else
            {
                if (SelectedCourse == hint_create_new_Course) { error_msg_cs_pl += "Please type in a new Course ID\n"; return; }
                if (SelectedCourse.First() != '$') { error_msg_cs_pl += "CourseID must start with $ sign\n"; }
            }
            if (SelectedCourse.Length > 16) error_msg_cs_pl += "New Course ID is longer than max(16) characters\n";

            if (string.IsNullOrEmpty(SelectedPlan)) error_msg_cs_pl += "Please select an existing Plan or create a new Plan\n";
            else
            {
                if (SelectedPlan == hint_create_new_Plan) { error_msg_cs_pl += "Please type in a new Plan ID\n"; return; }
                if (SelectedPlan.First() != '$') { error_msg_cs_pl += "PlanID must start with $ sign\n"; }
            }
            if (SelectedPlan.Length > 13) error_msg_cs_pl += "New Plan ID is longer than max(13) characters\n";

            if (combobox_CourseSelected != hint_create_new_Course && combobox_PlanSelected != hint_create_new_Plan && !string.IsNullOrEmpty(SelectedPlan) && SelectedPlan != hint_create_new_Plan)
            {
                var plan = PlanningItems.Single(p => p.Course.Id == SelectedCourse && p.PlanningItem != null && p.Id == SelectedPlan).PlanningItem;

                if (plan.StructureSet.Id != NewStructureSet)
                {
                    error_msg_cs_pl += $"Selected plan has a different structureSet [{plan.StructureSet.Id}] than specified [{NewStructureSet}]. Please create a new plan or change the structureSet selected above.\n";
                }
            }


            if(PTV_n_Rings_list.Count == 0)
            {
                error_msg_strS += "\nNo PTV found, please select and run check on a proper Structure Set first.\n";
            }
         
            foreach(var set_i in PTV_n_Rings_list)
            {
                if (set_i.RxDose < 0)
                {
                    error_msg += $"Rx Dose for PTV{set_i.xx} is negative.\n";
                }

                if (set_i.RxDose >= 100)
                {
                    error_msg += $"Rx Dose for PTV{set_i.xx} is above 100Gy.\n";
                }
            }

        }

        private bool is_all_errors_clear()
        {
            return error_msg == "" && error_msg_cs_pl == "" && error_msg_pat == "" && error_msg_strS == "";
        }

        public void clear_all_errors_msg()
        {
            error_msg = "";
            error_msg_cs_pl = "";
            error_msg_pat = "";
            error_msg_strS = "";
        }

        private async void RunScript()
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;

                check_if_all_info_provided();

                if (is_all_errors_clear())
                {
                    is_RunScript_enabled = false;

                    PTV_n_Rings_list.ToList().ForEach(
                      t =>
                      {
                          Log3_static.Information($" --- Set {t.ixx} PTV: [{t.PTVxx_Id}] [{t.vol_PTV}cc] [{t.RxDose}Gy]");
                      });


                    Log3_static.Information($"\n\n Start open/create course: [{SelectedCourse}] and plan: [{SelectedPlan}] \n\n");

                   //_patient.BeginModifications();

                   Course curcourse = _patient.Add_or_Select_Course(SelectedCourse);
                    await Task.Delay(10);


                    ExternalPlanSetup cureps = curcourse.Add_or_Select_Plan(SelectedPlan, StrS_toBeUsed);
                    await Task.Delay(10);

                    _app.SaveModifications();
                    
                    Informer.Inform("Setting up OPT structures (takes 2 minutes) ...");

                    await Task.Delay(10);

                    logger.WriteLine($"Patient: [{_patient.Id}]; Course: [{curcourse.Id}]; Plan: [{cureps.Id}]; StructureSet: [{NewStructureSet}];", Log_levels.info);

                    //SRS_Auto_Structures srs_auto_str = new SRS_Auto_Structures(StrS_toBeUsed, logger, AppName);

                    var reopend_cureps = await srs_auto_str.Create_OPT_Structures(cureps.Course.Id, cureps.Id);


                    if(reopend_cureps != null)
                    {
                        cureps = reopend_cureps;
                    }
                   

                    if (srs_auto_str.sucess_Create_OPT_Structures == false)
                    {
                        Close_window();
                        return;
                    }

                    _app.SaveModifications();


                    if (if_add_structures_only == true)
                    {
                        Informer.Inform("\nStop after adding all optimization structures as commanded."); await Task.Delay(100);
                        logger.WriteLine("Stop after adding all OPT structures", Log_levels.info);
                    }
                    else
                    {
                        await srs_auto_str.AutoPlan(cureps, MachineID, if_jaw_tracking, if_stop_before_OPT, if_use_existing_beams);

                        _app.SaveModifications();

                        if (srs_auto_str.sucess_AutoPlan_SRS)
                        {
                            //MessageBox.Show($"SRS AutoPlan has completed successfully for \n\nPatient: {_patient.Id}\nCourse: {curcourse.Id}\nPlan: {cureps.Id}\n\nwith structure set {StrS_toBeUsed.Id}", AppName);
                            Informer.Inform($"\nSRS AutoPlan has completed successfully for\nPatient: {cureps.Course.Patient.Id}\nCourse: {cureps.Course.Id}\nPlan: {cureps.Id}\nwith structure set {cureps.StructureSet.Id}\n\nChanges made by script saved.");
                        }
                        else
                        {
                            Informer.Inform($"\nSRS AutoPlan didn't fully complete. But partial changes saved.");
                        }
                    }

                    //Close_window();
                    Informer.Inform("\nScript finished."); await Task.Delay(100);

                    btn_content_Cancel_or_Close = "Close";

                }
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }

        }

    }
}

