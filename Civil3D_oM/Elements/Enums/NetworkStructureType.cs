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

using System.ComponentModel;

namespace BH.oM.Adapters.Civil3D.Elements
{
    [Description("Defines the purpose of a structure in a pipe network.")]
    public enum NetworkStructureType
    {
        [Description("The structure type is not known or not set.")]
        Undefined,
        [Description("A chamber that gives access to the pipes, such as a manhole or inspection chamber.")]
        Manhole,
        [Description("An inlet that collects surface water through a grate, such as a gully.")]
        GrateInlet,
        [Description("An inlet that collects surface water through an opening in the kerb.")]
        KerbInlet,
        [Description("An inlet with both a grate and a kerb opening.")]
        CombinationInlet,
        [Description("A point where the network discharges, such as a headwall.")]
        Outfall,
    }
}
