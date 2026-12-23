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

using BH.oM.Analytical.Elements;
using BH.oM.Base;
using BH.oM.Geometry;
using BH.oM.Spatial.ShapeProfiles;

using System.ComponentModel;

namespace BH.oM.Adapters.Civil3D.Elements
{
    [Description("A pipe in a pipe network, defined by its 3D centreline. Invert levels are found from the centreline and the profile with Query.StartInvert and Query.EndInvert.")]
    public class NetworkPipe : BHoMObject, ILink<INode>
    {
        /***************************************************/
        /**** Public Properties                         ****/
        /***************************************************/

        [Description("Structure at the start of the pipe. Null if the start is not connected.")]
        public virtual INode Start { get; set; } = null;

        [Description("Structure at the end of the pipe. Null if the end is not connected.")]
        public virtual INode End { get; set; } = null;

        [Description("3D centreline of the pipe's bore from start to end, in metres. A Line for a straight pipe or an Arc for a curved one. Z is the level of the centre of the bore, not the invert.")]
        public virtual ICurve Centreline { get; set; } = null;

        [Description("Cross section of the pipe with its wall thickness: a TubeProfile if it is round or a BoxProfile if it is rectangular. Null if the shape is not supported, such as an egg-shaped pipe.")]
        public virtual IProfile Profile { get; set; } = null;

        [Description("Name of the pipe's part family in the network's parts list.")]
        public virtual string PartFamily { get; set; } = "";

        [Description("Name of the pipe's part size in the network's parts list.")]
        public virtual string PartSize { get; set; } = "";

        /***************************************************/
    }
}
