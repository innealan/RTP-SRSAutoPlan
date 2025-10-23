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

using AP_lib;
using Lib3_ESAPI;
using SRSDetailsExtract;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Media3D;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;

namespace SRS_AutoPlan
{
    public static partial class EsapiExtensions
    {
        public static void Add_SRS_Beam(this ExternalPlanSetup cureps, double tableangle, Point3D tp, ExternalBeamMachineParameters ebmp, double gantryAngle, double gantryStop, Structure fit_to_str, string BeamName, VVector isocenter)
        {
            double colrotation = 0.0;

            //get vector normal to table rotation plane
            Point3D nrp = new Point3D(Math.Sin(tableangle * Math.PI / 180.0d), 0.0d, Math.Cos(tableangle * Math.PI / 180.0d));
            double cpl = tp.CrossProduct(nrp).Length();
            double dpl = tp.DotProduct(nrp);
            colrotation = cpl < dpl ? 0.0 + 15.0 : 90.0 + 15.0;

            GantryDirection gdr;
            if (BeamName.StartsWith("CW"))
            {
                gdr = GantryDirection.Clockwise;
            }
            else if (BeamName.StartsWith("CCW"))
            {
                gdr = GantryDirection.CounterClockwise;
            }
            else
            {
                throw new Exception("Please name a beam starting with CW or CCW");
            }

            Beam VMAT1 = cureps.AddArcBeam(ebmp, new VRect<double>(-dpl - 30, -cpl - 30, dpl + 30, cpl + 30), colrotation, gantryAngle, gantryStop, gdr, tableangle, isocenter);
            VMAT1.FitCollimatorToStructure(new FitToStructureMargins(40), fit_to_str, true, true, false);
            VMAT1.Id = BeamName;
        }


        public static void Add_SRS_Beam(this ExternalPlanSetup cureps, double tableangle, List<Point3D> PTVCenters, ExternalBeamMachineParameters ebmp, double gantryAngle, double gantryStop, string BeamName, VVector isocenter)
        {
            Rect collrect = SRSBeamSetup.CollRect(PTVCenters, 360-tableangle);  // 360 - tableangle is not a mistake, it is to correct Eclipse V15 idiosyncrasy. This situation may change in the future.
            CollSettings collsettings = SRSBeamSetup.GetCollsettings(collrect);

            GantryDirection gdr;
            if (BeamName.StartsWith("CW"))
            {
                gdr = GantryDirection.Clockwise;
            }
            else if (BeamName.StartsWith("CCW"))
            {
                gdr = GantryDirection.CounterClockwise;
            }
            else
            {
                throw new Exception("Please name a beam starting with CW or CCW");
            }

            Beam VMAT1 = cureps.AddArcBeam(ebmp, new VRect<double>(collsettings.X1, collsettings.Y1, collsettings.X2, collsettings.Y2), collsettings.CollAngle, gantryAngle, gantryStop, gdr, tableangle, isocenter);
         
            VMAT1.Id = BeamName;
        }


        public static void Add_Setup_Beam(this ExternalPlanSetup cureps, double tableangle, VRect<double> jawPositions, double CollAngle, ExternalBeamMachineParameters ebmp, double gantryAngle, string BeamName, VVector isocenter)
        {
            Beam setup_beam = cureps.AddSetupBeam(ebmp, jawPositions, CollAngle, gantryAngle, tableangle, isocenter);
            
            setup_beam.Id = BeamName;
        }


    }
}

