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
using BH.oM.Quantities.Attributes;
using BH.oM.Spatial.ShapeProfiles;

using System.ComponentModel;

namespace BH.oM.Adapters.Civil3D.Elements
{
    [Description("A structure in a gravity pipe network, such as a manhole, inlet or outfall. Pipes refer to the structures at their ends.")]
    public class NetworkStructure : BHoMObject, INode
    {
        /***************************************************/
        /**** Public Properties                         ****/
        /***************************************************/

        [Description("Insertion point of the structure, in metres. Z is the rim (cover) level.")]
        public virtual Point Position { get; set; } = null;

        [Length]
        [Description("Level of the sump (inside bottom) of the structure, in metres. NaN if the structure has no sump level.")]
        public virtual double SumpLevel { get; set; } = double.NaN;

        [Angle]
        [Description("Plan rotation of the structure in radians, anticlockwise from the X axis. The width of a BoxProfile lies along this direction.")]
        public virtual double Orientation { get; set; } = 0.0;

        [Description("Plan shape of the structure with its wall thickness: a TubeProfile if it is round or a BoxProfile if it is rectangular. Null if the structure has no walls, such as a headwall or a junction without a chamber.")]
        public virtual IProfile Profile { get; set; } = null;

        [Description("Purpose of the structure.")]
        public virtual NetworkStructureType StructureType { get; set; } = NetworkStructureType.Undefined;

        [Description("Name of the structure's part family in the network's parts list.")]
        public virtual string PartFamily { get; set; } = "";

        [Description("Name of the structure's part size in the network's parts list.")]
        public virtual string PartSize { get; set; } = "";

        /***************************************************/
    }
}
