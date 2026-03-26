namespace Griddy.Chart;

public enum XlChartType
{
    //	3D Area.
    xl3DArea = -4098,
    //	3D Stacked Area.
    xl3DAreaStacked = 78,
    //	100% Stacked Area.
    xl3DAreaStacked100 = 79,
    //	3D Clustered Bar.
    xl3DBarClustered = 60,
    //	3D Stacked Bar.
    xl3DBarStacked = 61,
    //	3D 100% Stacked Bar.
    xl3DBarStacked100 = 62,
    //	3D Column.
    xl3DColumn = -4100,
    //	3D Clustered Column.
    xl3DColumnClustered = 54,
    //	3D Stacked Column.
    xl3DColumnStacked = 55,
    //	3D 100% Stacked Column.
    xl3DColumnStacked100 = 56,
    //	3D Line.
    xl3DLine = -4101,
    //	3D Pie.
    xl3DPie = -4102,
    //	Exploded 3D Pie.
    xl3DPieExploded = 70,
    //	Area.
    xlArea = 1,
    //	Area Ex.
    xlAreaEx = 135,
    //	Stacked Area.
    xlAreaStacked = 76,
    //	100% Stacked Area.
    xlAreaStacked100 = 77,
    //	100% Stacked Area Ex.
    xlAreaStacked100Ex = 137,
    //	Stacked Area Ex.
    xlAreaStackedEx = 136,
    //	Clustered Bar.
    xlBarClustered = 57,
    //	Clustered Bar Ex.
    xlBarClusteredEx = 132,
    //	Bar of Pie.
    xlBarOfPie = 71,
    //	Stacked Bar.
    xlBarStacked = 58,
    //	100% Stacked Bar.
    xlBarStacked100 = 59,
    //	100% Stacked Bar Ex.
    xlBarStacked100Ex = 134,
    //	Stacked Bar Ex.
    xlBarStackedEx = 133,
    //	Box & Whisker.
    xlBoxwhisker = 121,
    //	Bubble.
    xlBubble = 15,
    //	Bubble with 3D effects.
    xlBubble3DEffect = 87,
    //	Bubble Ex.
    xlBubbleEx = 139,
    //	Clustered Column.
    xlColumnClustered = 51,
    //	Clustered Column Ex.
    xlColumnClusteredEx = 124,
    //	Stacked Column.
    xlColumnStacked = 52,
    //	100% Stacked Column.
    xlColumnStacked100 = 53,
    //	100% Stacked Column Ex.
    xlColumnStackedEx = 125,
    //	Custom Combination.
    xlCombo = -4152,
    //	Stacked Area - Clustered Column.
    xlComboAreaStackedColumnClustered = 115,
    xlComboColumnClusteredLine = 113,//	Clustered Column - Line.
    xlComboColumnClusteredLineSecondaryAxis = 114,//	Clustered Column - Line on Secondary Axis.
    xlConeBarClustered = 102,//	Clustered Cone Bar.
    xlConeBarStacked = 103,//	Stacked Cone Bar.
    xlConeBarStacked100 = 104,//	100% Stacked Cone Bar.
    xlConeCol = 105,//	3D Cone Column.
    xlConeColClustered = 99,//	Clustered Cone Column.
    xlConeColStacked = 100,//	Stacked Cone Column.
    xlConeColStacked100 = 101,//	100% Stacked Cone Column.
    xlCylinderBarClustered = 95,//	Clustered Cylinder Bar.
    xlCylinderBarStacked = 96,//	Stacked Cylinder Bar.
    xlCylinderBarStacked100 = 97,//	100% Stacked Cylinder Bar.
    xlCylinderCol = 98,//	3D Cylinder Column.
    xlCylinderColClustered = 92,//	Clustered Cone Column.
    xlCylinderColStacked = 93,//	Stacked Cone Column.
    xlCylinderColStacked100 = 94,//	100% Stacked Cylinder Column.
    xlDoughnut = -4120,//	Doughnut.
    xlDoughnutEx = 131,//	Doughnut Ex.
    xlDoughnutExploded = 80,//	Exploded Doughnut.
    xlFunnel = 123,//	Funnel.
    xlHistogram = 118,//	Histogram
    xlLine = 4,//	Line.
    xlLineEx = 127,//	Line Ex.
    xlLineMarkers = 65,//	Line with Markers.
    xlLineMarkersStacked = 66,//	Stacked Line with Markers.
    xlLineMarkersStacked100 = 67,//	100% Stacked Line with Markers.
    xlLineStacked = 63,//	Stacked Line.
    //	100% Stacked Line.
    xlLineStacked100 = 64,
    //	100% Stacked Line Ex.
    xlLineStacked100Ex = 129,
    //	Stacked Line Ex.
    xlLineStackedEx = 128,
    //	Other Combinations.
    xlOtherCombinations = 116,
    //	Pareto.
    xlPareto = 122,
    //	Pie.
    xlPie = 5,
    //	Pie Ex.
    xlPieEx = 130,
    //	Exploded Pie.
    xlPieExploded = 69,
    //	Pie of Pie.
    xlPieOfPie = 68,
    //	Clustered Pyramid Bar.
    xlPyramidBarClustered = 109,
    //	Stacked Pyramid Bar.
    xlPyramidBarStacked = 110,
    //	100% Stacked Pyramid Bar.
    xlPyramidBarStacked100 = 111,
    //	3D Pyramid Column.
    xlPyramidCol = 112,
    //	Radar.
    xlRadar = -4151,
    //	Filled Radar.
    xlRadarFilled = 82,
    //	Radar with Data Markers.
    xlRadarMarkers = 81,
    //	Map chart.
    xlRegionMap = 140,
    //	High-Low-Close.
    xlStockHLC = 88,
    //	Open-High-Low-Close.
    xlStockOHLC = 89,
        //	Volume-High-Low-Close.
    xlStockVHLC = 90,
    //	Volume-Open-High-Low-Close.
    xlStockVOHLC = 91,
    //	Suggested.
    xlSuggestedChart = -2,
    //	Sunburst.
    xlSunburst = 120,
    //	3D Surface.
    xlSurface = 83,
    //	Surface (Top View).
    xlSurfaceTopView = 85,
    //	Surface (Top View wireframe).
    xlSurfaceTopViewWireframe = 86,
    //	3D Surface (wireframe).
    xlSurfaceWireframe = 84,
    //	Treemap.
    xlTreemap = 117,
    //	Waterfall.
    xlWaterfall = 119,
    //	Scatter.
    xlXYScatter = -4169,
    //	Scatter Ex.
    xlXYScatterEx = 138,
    //	Scatter with Lines.
    xlXYScatterLines = 74,
    //	Scatter with Lines and No Data Markers.
    xlXYScatterLinesNoMarkers = 75,
    //	Scatter with Smoothed Lines.
    xlXYScatterSmooth = 72,
    //	Scatter with Smoothed Lines and No Data Markers.
    xlXYScatterSmoothNoMarkers = 73,
}