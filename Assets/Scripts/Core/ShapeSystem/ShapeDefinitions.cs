
public static class ShapeDefinitions
{
    public static void RegisterAll()
    {
        ShapeRegistry.RegisterTemplate(new ShapeTemplate("T-Shape", priority: 40, 
            matrix: new bool[,]
            {
                { true, true, true},
                { false, true, false},
                { false, true, false},
            })
        {
            Produces = PieceKind.Tnt 
        });
        
        ShapeRegistry.RegisterTemplate(new ShapeTemplate("L1-Shape", priority: 40, 
            matrix: new bool[,]
            {
                { true, true, true},
                { false, false, true},
                { false, false, true},
            })
        {
            Produces = PieceKind.Tnt 
        });
        
        ShapeRegistry.RegisterTemplate(new ShapeTemplate("L2-Shape", priority: 40, 
            matrix: new bool[,]
            {
                { true, true, true},
                { true, false, false},
                { true, false, false},
            })
        {
            Produces = PieceKind.Tnt 
        });
        
        ShapeRegistry.RegisterTemplate(new ShapeTemplate("Cross-Shape", priority: 39,
            matrix: new bool[,]
            {
                { false, true, false },
                { true, true, true },
                { false, true, false },
            })
        {
            Produces = PieceKind.Tnt,
            MatchesGroupRuns = (horizontal, vertical) => horizontal >= 3 && vertical >= 3
        });

        ShapeRegistry.RegisterTemplate(new ShapeTemplate("Square-Shape", priority: 20, 
            matrix: new bool[,]
            {
                { true, true},
                { true, true},
            })
        {
            Produces = PieceKind.Propeller,
            MarksGroupCells = true
        });
        
        ShapeRegistry.RegisterTemplate(new ShapeTemplate("Line3-Shape", priority: 1, 
            matrix: new bool[,]
            {
                { true, true, true }
            })
        {
            Produces = PieceKind.Normal,
            MarksGroupCells = true
        });

        ShapeRegistry.RegisterTemplate(new ShapeTemplate("Line4-Shape", priority: 30, 
            matrix: new bool[,]
            {
                { true, true, true, true }
            })
        {
            Produces = PieceKind.Rocket 
        });

        ShapeRegistry.RegisterTemplate(new ShapeTemplate("Line5-Shape", priority: 50, 
            matrix: new bool[,]
            {
                { true, true, true, true, true }
            })
        {
            Produces = PieceKind.LightBall 
        });
    }
}
