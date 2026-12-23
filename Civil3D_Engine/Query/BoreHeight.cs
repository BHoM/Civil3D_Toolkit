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

using BH.oM.Adapters.Civil3D.Elements;
using BH.oM.Base.Attributes;
using BH.oM.Quantities.Attributes;
using BH.oM.Spatial.ShapeProfiles;

using System.ComponentModel;

namespace BH.Engine.Adapters.Civil3D
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Gets the internal height of a pipe: the internal diameter of a round pipe, or the clear height of a rectangular one.")]
        [Input("pipe", "Pipe to get the internal height of.")]
        [Output("height", "Internal height of the pipe. NaN if its profile is not a TubeProfile or a BoxProfile.", typeof(Length))]
        public static double BoreHeight(this NetworkPipe pipe)
        {
            if (pipe == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the internal height of a null pipe.");
                return double.NaN;
            }

            switch (pipe.Profile)
            {
                case TubeProfile tube:
                    return tube.Diameter - 2 * tube.Thickness;
                case BoxProfile box:
                    return box.Height - 2 * box.Thickness;
                default:
                    BH.Engine.Base.Compute.RecordError($"Cannot get the internal height of pipe {pipe.Name}: its profile must be a TubeProfile or a BoxProfile.");
                    return double.NaN;
            }
        }

        /***************************************************/
    }
}
