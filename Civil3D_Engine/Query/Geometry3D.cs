/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2026, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *                                           
 *                                                                              
 * The BHoM is free software: you can redistribute it and/or modify         
 * it under the terms of the GNU Lesser General Public License as published by  
 * the Free Software Foundation, either version 3.0 of the License, or          
 * (at your option) any later version.                                          
 *                                                                              
 * The BHoM is distributed in the hope that it will be useful,              
 * but WITHOUT ANY WARRANTY; without even the implied warranty of               
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the                 
 * GNU Lesser General Public License for more details.                          
 *                                                                            
 * You should have received a copy of the GNU Lesser General Public License     
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.      
 */

using BH.Engine.Geometry;
using BH.oM.Adapters.Civil3D.Elements;
using BH.oM.Base.Attributes;
using BH.oM.Geometry;
using BH.oM.Spatial.ShapeProfiles;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Adapters.Civil3D
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the outside shape of a pipe in 3D, for viewing. Curved rectangular pipes are drawn as straight pieces.")]
        [Input("pipe", "Pipe to get the 3D shape of.")]
        [Output("shape", "Outside of the pipe as a solid. Null if the pipe has no centreline or its profile is not a TubeProfile or a BoxProfile.")]
        public static IGeometry Geometry3D(this NetworkPipe pipe)
        {
            if (pipe == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the 3D geometry of a null pipe.");
                return null;
            }

            //Incomplete pipes have no shape to show, which is not an error: this method is called for every object that is displayed.
            if (pipe.Centreline == null)
                return null;

            switch (pipe.Profile)
            {
                case TubeProfile tube:
                    return new Pipe { Centreline = pipe.Centreline, Radius = tube.Diameter / 2, Capped = true };
                case BoxProfile box:
                    return BoxPipe(pipe.Centreline, box);
                default:
                    return null;
            }
        }

        /***************************************************/

        [Description("Gets the outside shape of a pipe network structure in 3D, for viewing: its plan shape from the rim down to the sump. Cones, frames and covers are not included.")]
        [Input("structure", "Structure to get the 3D shape of.")]
        [Output("shape", "Outside of the structure as a solid. Null if the structure has no position, no sump below its rim, or its profile is not a TubeProfile or a BoxProfile.")]
        public static IGeometry Geometry3D(this NetworkStructure structure)
        {
            if (structure == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the 3D geometry of a null structure.");
                return null;
            }

            //Written so that a sump level of NaN also returns null
            Point rim = structure.Position;
            if (rim == null || !(structure.SumpLevel < rim.Z))
                return null;

            ICurve outline;
            switch (structure.Profile)
            {
                case TubeProfile tube:
                    outline = new Circle { Centre = rim, Normal = Vector.ZAxis, Radius = tube.Diameter / 2 };
                    break;
                case BoxProfile box:
                    Vector alongWidth = new Vector { X = Math.Cos(structure.Orientation), Y = Math.Sin(structure.Orientation) };
                    Vector alongHeight = new Vector { X = -alongWidth.Y, Y = alongWidth.X };
                    outline = Rectangle(rim, alongWidth * box.Width, alongHeight * box.Height);
                    break;
                default:
                    return null;
            }

            return new Extrusion { Curve = outline, Direction = new Vector { Z = structure.SumpLevel - rim.Z }, Capped = true };
        }

        /***************************************************/

        [Description("Gets the outside shape of all pipes and structures of a pipe network in 3D, for viewing.")]
        [Input("network", "Pipe network to get the 3D shape of.")]
        [Output("shapes", "Shapes of the pipes, followed by those of the structures. Pipes and structures without a shape are left out.")]
        public static CompositeGeometry Geometry3D(this PipeNetwork network)
        {
            if (network == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the 3D geometry of a null pipe network.");
                return null;
            }

            IEnumerable<IGeometry> pipes = network.Pipes?.Where(x => x != null).Select(x => x.Geometry3D()) ?? new List<IGeometry>();
            IEnumerable<IGeometry> structures = network.Structures?.Where(x => x != null).Select(x => x.Geometry3D()) ?? new List<IGeometry>();
            return new CompositeGeometry { Elements = pipes.Concat(structures).Where(x => x != null).ToList() };
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static IGeometry BoxPipe(ICurve centreline, BoxProfile box)
        {
            int pieces = centreline is Line ? 1 : 16;
            List<Point> points = Enumerable.Range(0, pieces + 1).Select(x => centreline.IPointAtParameter((double)x / pieces)).ToList();

            List<IGeometry> extrusions = new List<IGeometry>();
            for (int i = 0; i < pieces; i++)
            {
                Vector direction = points[i + 1] - points[i];
                if (direction.Length() < Tolerance.Distance)
                    continue;

                //The width stays horizontal. A vertical pipe has no horizontal direction of its own, so X is used.
                Vector alongWidth = direction.CrossProduct(Vector.ZAxis);
                alongWidth = alongWidth.Length() < Tolerance.Distance ? Vector.XAxis : alongWidth.Normalise();
                Vector alongHeight = alongWidth.CrossProduct(direction).Normalise();

                extrusions.Add(new Extrusion { Curve = Rectangle(points[i], alongWidth * box.Width, alongHeight * box.Height), Direction = direction, Capped = true });
            }

            if (extrusions.Count == 0)
                return null;

            return extrusions.Count == 1 ? extrusions[0] : new CompositeGeometry { Elements = extrusions };
        }

        /***************************************************/

        //Closed rectangle around a centre point, with its sides given as vectors.
        private static Polyline Rectangle(Point centre, Vector width, Vector height)
        {
            Point corner = centre - width / 2 - height / 2;
            return new Polyline { ControlPoints = new List<Point> { corner, corner + width, corner + width + height, corner + height, corner } };
        }

        /***************************************************/
    }
}
