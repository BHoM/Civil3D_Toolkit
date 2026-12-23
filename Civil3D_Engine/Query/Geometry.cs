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
using BH.oM.Geometry;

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

        [Description("Gets the centreline of a pipe.")]
        [Input("pipe", "Pipe to get the centreline of.")]
        [Output("centreline", "3D centreline of the pipe.")]
        public static ICurve Geometry(this NetworkPipe pipe)
        {
            if (pipe == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the geometry of a null pipe.");
                return null;
            }

            return pipe.Centreline;
        }

        /***************************************************/

        [Description("Gets the insertion point of a pipe network structure, at its rim level.")]
        [Input("structure", "Structure to get the insertion point of.")]
        [Output("point", "Insertion point of the structure.")]
        public static Point Geometry(this NetworkStructure structure)
        {
            if (structure == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the geometry of a null structure.");
                return null;
            }

            return structure.Position;
        }

        /***************************************************/

        [Description("Gets the pipe centrelines and structure insertion points of a pipe network.")]
        [Input("network", "Pipe network to get the geometry of.")]
        [Output("geometry", "Centrelines of the pipes, followed by the insertion points of the structures.")]
        public static CompositeGeometry Geometry(this PipeNetwork network)
        {
            if (network == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot get the geometry of a null pipe network.");
                return null;
            }

            IEnumerable<IGeometry> centrelines = network.Pipes?.Select<NetworkPipe, IGeometry>(x => x?.Centreline) ?? new List<IGeometry>();
            IEnumerable<IGeometry> points = network.Structures?.Select<NetworkStructure, IGeometry>(x => x?.Position) ?? new List<IGeometry>();
            return new CompositeGeometry { Elements = centrelines.Concat(points).Where(x => x != null).ToList() };
        }

        /***************************************************/
    }
}
