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

using BHC = BH.oM.Adapters.Civil3D.Elements;
using BH.oM.Base.Attributes;
using BHG = BH.oM.Geometry;
using BH.oM.Spatial.ShapeProfiles;

using Autodesk.AutoCAD.DatabaseServices;
using ACG = Autodesk.AutoCAD.Geometry;
using ADC = Autodesk.Civil.DatabaseServices;

using System.ComponentModel;

namespace BH.Civil3D.Engine.Core
{
    public static partial class Convert
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Converts a Civil 3D gravity Pipe to BH.oM.Adapters.Civil3D.Elements.NetworkPipe, in drawing units. " +
                     "Start and End are left empty, because the structures at the pipe ends are converted with the network.")]
        [Input("c3dPipe", "A Civil 3D Pipe to convert.")]
        [Input("transaction", "Open transaction, used to look up the names of the pipe's part family and size.")]
        [Output("pipe", "The converted BH.oM.Adapters.Civil3D.Elements.NetworkPipe. Its Profile is null if the pipe is neither round nor rectangular.")]
        public static BHC.NetworkPipe FromCivil3D(this ADC.Pipe c3dPipe, Transaction transaction)
        {
            if (c3dPipe == null || transaction == null)
            {
                BH.Engine.Base.Compute.RecordError("A pipe and a transaction are needed to convert a Civil 3D pipe.");
                return null;
            }

            return new BHC.NetworkPipe
            {
                Name = c3dPipe.Name,
                Centreline = PipeCentreline(c3dPipe),
                Profile = PipeProfile(c3dPipe),
                PartFamily = PartFamilyName(c3dPipe, transaction),
                PartSize = PartSizeName(c3dPipe, transaction)
            };
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        //A curved pipe with a fall is a helix, which BHoM does not have, so it becomes the arc through its start, middle and end.
        private static BHG.ICurve PipeCentreline(ADC.Pipe pipe)
        {
            ACG.Point3d start = pipe.StartPoint;
            ACG.Point3d end = pipe.EndPoint;
            BHG.Line line = new BHG.Line { Start = start.FromCivil3D(), End = end.FromCivil3D() };
            if (pipe.SubEntityType == ADC.PipeSubEntityType.Straight)
                return line;

            //Three points this close to a straight line do not reliably define an arc
            ACG.Point3d middle = pipe.GetPointAtParam(0.5);
            if (middle.DistanceTo(start + (end - start) / 2) < BHG.Tolerance.MacroDistance)
                return line;

            using (Arc arc = (Arc)Curve.CreateFromGeCurve(new ACG.CircularArc3d(start, middle, end)))
            {
                return arc.FromCivil3D();
            }
        }

        /***************************************************/

        //The size is built from the bore, so that inverts found from the profile are exact.
        private static IProfile PipeProfile(ADC.Pipe pipe)
        {
            double wall = pipe.WallThickness;
            if (!(wall > 0))
                return null;

            switch (pipe.CrossSectionalShape)
            {
                case ADC.SweptShapeType.Circular:
                    return BH.Engine.Spatial.Create.TubeProfile(pipe.InnerDiameterOrWidth + 2 * wall, wall);
                case ADC.SweptShapeType.Rectangular:
                    return BH.Engine.Spatial.Create.BoxProfile(pipe.InnerHeight + 2 * wall, pipe.InnerDiameterOrWidth + 2 * wall, wall);
                default:
                    return null;
            }
        }

        /***************************************************/
    }
}
