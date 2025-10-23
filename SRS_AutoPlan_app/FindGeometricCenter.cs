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
