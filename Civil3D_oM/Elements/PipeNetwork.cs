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

using BH.oM.Base;

using System.Collections.Generic;
using System.ComponentModel;

namespace BH.oM.Adapters.Civil3D.Elements
{
    [Description("A gravity pipe network, such as a storm or foul drainage network, made of pipes and the structures they connect.")]
    public class PipeNetwork : BHoMObject
    {
        /***************************************************/
        /**** Public Properties                         ****/
        /***************************************************/

        [Description("User description of the network.")]
        public virtual string Description { get; set; } = "";

        [Description("Name of the Civil 3D parts list that the network's part families and sizes belong to.")]
        public virtual string PartsList { get; set; } = "";

        [Description("Pipes of the network. Their Start and End refer to structures in Structures.")]
        public virtual List<NetworkPipe> Pipes { get; set; } = new List<NetworkPipe>();

        [Description("Structures of the network, such as manholes, inlets and outfalls, including any with no pipes connected.")]
        public virtual List<NetworkStructure> Structures { get; set; } = new List<NetworkStructure>();

        /***************************************************/
    }
}
