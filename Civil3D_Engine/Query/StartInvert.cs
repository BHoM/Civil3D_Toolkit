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
using BH.oM.Quantities.Attributes;

using System.ComponentModel;

namespace BH.Engine.Adapters.Civil3D
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the invert (inside bottom) level at the start of a pipe, which is half the internal height below its centreline.")]
        [Input("pipe", "Pipe to get the start invert level of.")]
        [Output("level", "Invert level at the start of the pipe. NaN if the pipe has no centreline or its profile is not supported.", typeof(Length))]
        public static double StartInvert(this NetworkPipe pipe)
        {
            Point start = pipe?.Centreline?.IStartPoint();
            if (start == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the start invert of a pipe that is null or has no centreline.");
                return double.NaN;
            }

            return start.Z - pipe.BoreHeight() / 2;
        }

        /***************************************************/
    }
}
