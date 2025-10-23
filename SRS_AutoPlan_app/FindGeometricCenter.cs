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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;
using VMS.TPS.Common.Model.API;

namespace Lib3_ESAPI
{
    public static partial class Esapi_ext
    {
        public static Point3D FindGeometricCenter(this List<Structure> ptvlist)
        {
            Point3D returnvalue;

            //find center of targets
            List<Point3D> boundl = new List<Point3D>();

            foreach (Structure ptvstruct in ptvlist)
            {
                boundl.Add(new Point3D(ptvstruct.MeshGeometry.Bounds.X, ptvstruct.MeshGeometry.Bounds.Y, ptvstruct.MeshGeometry.Bounds.Z));
                boundl.Add(new Point3D(ptvstruct.MeshGeometry.Bounds.X + ptvstruct.MeshGeometry.Bounds.SizeX, ptvstruct.MeshGeometry.Bounds.Y + ptvstruct.MeshGeometry.Bounds.SizeY, ptvstruct.MeshGeometry.Bounds.Z + ptvstruct.MeshGeometry.Bounds.SizeZ));
            }
            Point3D bound_min = new Point3D(boundl.Min(x => x.X), boundl.Min(x => x.Y), boundl.Min(x => x.Z));
            Point3D bound_max = new Point3D(boundl.Max(x => x.X), boundl.Max(x => x.Y), boundl.Max(x => x.Z));

            returnvalue = new Point3D(Math.Round((bound_min.X + bound_max.X) / 2.0d), Math.Round((bound_min.Y + bound_max.Y) / 2.0d), Math.Round((bound_min.Z + bound_max.Z) / 2.0d));
            return returnvalue;

        }



    }
}

