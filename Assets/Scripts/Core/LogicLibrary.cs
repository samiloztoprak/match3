using System;
using System.Collections.Generic;

namespace LogicLibrary
{
    public static class BoardLogic
    {
        public static bool IsSwappableIndexes(int x1, int y1, int x2, int y2)
        {
            return Math.Abs(x1-x2) + Math.Abs(y1 - y2) == 1;
        }

        public static bool IsValidIndex(int x1, int y1, Board board)
        {
            return !(x1 < 0 || y1 < 0 || x1 >= board.Width || y1 >= board.Height);
        }

        public static bool IsPieceLocked(Piece piece)
        {
            return piece.Flags.HasFlag(PieceFlags.Locked);
        }
        
        public static bool IsPieceMoveable(Piece piece)
        {
            return piece.Flags.HasFlag(PieceFlags.Movable);
        }
        
        public static bool IsPieceMatchable(Piece piece)
        {
            return piece.Flags.HasFlag(PieceFlags.CanMatch);
        }
        
        public static bool CanMatchAt(Board board, Piece piece, int x, int y)
        {
            return piece != null && IsPieceMatchable(piece)
                && (!IsPieceLocked(piece) || board.GetOverlayPieceAt(x, y) is LockPiece);
        }

        public static bool IsPieceTargetableByPropeller(Piece piece)
        {
            return piece.Flags.HasFlag(PieceFlags.TargetableByPropeller);
        }
        
        public static bool IsPieceCollectable(Piece piece)
        {
            return piece.Flags.HasFlag(PieceFlags.Collectable);
        }
        
        public static bool IsPieceCrossFillable(Piece piece)
        {
            return piece.Flags.HasFlag(PieceFlags.CrossFill);
        }
        
        public static bool IsColorTargetable(Piece piece)
        {
            return IsPieceMatchable(piece) && !IsPieceLocked(piece) && piece.Color != PieceColor.Empty;
        }
        
        public static bool IsCellSwapBlocked(Board board, int x, int y)
        {
            Piece piece = board.GetCell(x, y);
            if (piece != null && IsPieceLocked(piece))
            {
                return true;
            }

            return false;
        }
        
        public static bool IsVoid(Piece piece)
        {
            return piece.Flags.HasFlag(PieceFlags.Void);
        }
        
        public static void AddFlag(Piece piece, PieceFlags flags)
        {
            piece.Flags |= flags;
        }

        public static void RemoveFlag(Piece piece, PieceFlags flags)
        {
            piece.Flags &= ~flags;
        }
        
        // A cell is an exit when no playable cell is left below it: the bottom row,
        // or a cell with only holes beneath. Holes in the middle of a column are not exits;
        // pieces (toys included) fall through them to the cells below.
        public static bool IsExit(Board board, int x, int y)
        {
            Piece piece = board.GetCell(x, y);
            if (piece == null || IsVoid(piece))
            {
                return false;
            }

            for (int below = y + 1; below < board.Height; below++)
            {
                Piece under = board.GetCell(x, below);
                if (under == null || !IsVoid(under))
                {
                    return false;
                }
            }
            return true;
        }
    }

    public static class MatchLogic
    {
        public static List<HashSet<(int, int)>> FindClusters(Board board, HashSet<(int, int)> matchSet)
        {
            return FindClusters(matchSet);
        }

        private static List<HashSet<(int, int)>> FindClusters(HashSet<(int, int)> matchSet)
        {
            List<HashSet<(int, int)>> clusters = new List<HashSet<(int, int)>>();
            HashSet<(int,int)> visited = new HashSet<(int, int)>();
            (int directionX, int directionY)[] directions = { (1, 0),  (-1, 0), (0, 1), (0, -1) };

            foreach (var cell in matchSet)
            {
                if (visited.Contains(cell))
                {
                    continue;
                }
                
                HashSet<(int, int)> cluster = new HashSet<(int, int)>();
                Queue<(int, int)> queue = new Queue<(int, int)>();
                queue.Enqueue(cell);
                visited.Add(cell);

                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    cluster.Add(current);

                    foreach (var (directionX, directionY) in directions)
                    {
                        var neighbor = (current.Item1 + directionX, current.Item2 + directionY);
                        if (matchSet.Contains(neighbor) && !visited.Contains(neighbor))
                        {
                            visited.Add(neighbor);
                            queue.Enqueue(neighbor);
                        }
                    }
                }
                clusters.Add(cluster);
            }
            return  clusters;
        }
        
        public static List<(ShapeTemplate template, HashSet<(int, int)> cells)> FindMatches(Board board)
        {
            List<(ShapeTemplate template, HashSet<(int, int)> cells)> allMatches = new List<(ShapeTemplate, HashSet<(int, int)>)>();
            HashSet<(int, int)> visited = new HashSet<(int, int)>();
            (int directionX, int  directionY)[] directions = { (1, 0), (-1, 0), (0, 1), (0, -1) };

            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    Piece piece = board.GetCell(x, y);
                    if (!BoardLogic.CanMatchAt(board, piece, x, y))
                    {
                        continue;
                    }

                    if (visited.Contains((x, y)))
                    {
                        continue;
                    }
                    
                    HashSet<(int, int)> region = new HashSet<(int, int)>();
                    Queue<(int, int)> queue = new Queue<(int, int)>();
                    queue.Enqueue((x, y));
                    visited.Add((x, y));

                    while (queue.Count > 0)
                    {
                        var current = queue.Dequeue();
                        region.Add(current);

                        foreach (var (directionX, directionY) in directions)
                        {
                            var neighbor = (current.Item1 + directionX, current.Item2 + directionY);

                            if (!BoardLogic.IsValidIndex(neighbor.Item1, neighbor.Item2, board) ||
                                visited.Contains(neighbor))
                            {
                                continue;
                            }
                            
                            Piece neighborPiece = board.GetCell(neighbor.Item1, neighbor.Item2);
                            if (!BoardLogic.CanMatchAt(board, neighborPiece, neighbor.Item1, neighbor.Item2))
                            {
                                continue;
                            }

                            if (neighborPiece.Color != piece.Color)
                            {
                                continue;
                            }
                            
                            visited.Add(neighbor);
                            queue.Enqueue(neighbor);
                        }
                    }
                    List<(ShapeTemplate template, HashSet<(int, int)> cells)> matchedShape = FindAllShapeMatchesInRegion(region);
                    allMatches.AddRange(matchedShape);
                }
            }
            return allMatches;
        }

        public static bool TemplateFitsAtOffset(HashSet<(int, int)> templateCells, int offsetX, int offsetY,
            HashSet<(int, int)> cells)
        {
            foreach (var (templateX, templateY) in templateCells)
            {
                if (!cells.Contains((templateX + offsetX, templateY + offsetY)))
                {
                    return false;
                }
            }
            return true;
        }

        public static (ShapeTemplate template, HashSet<(int, int)> matchedCells) FindBestShapeMatchWithPosition(
            HashSet<(int, int)> cells, int horizontalRun = 0, int verticalRun = 0)
        {
            if (cells.Count == 0)
            {
                return (null, null);
            }
            
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;

            foreach (var (x, y) in cells)
            {
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
            
            foreach (var template in ShapeRegistry.Templates)
            {
                if (template.MatchesGroupRuns?.Invoke(horizontalRun, verticalRun) == true)
                    return (template, cells);

                for (int i = 0; i < template.Rotations.Count; i++)
                {
                    var rotation = template.Rotations[i];
                    var (rotMaxX, rotMaxY) = template.RotationBounds[i];
                    
                    for (int offsetX = minX; offsetX <= maxX - rotMaxX; offsetX++)
                    {
                        for (int offsetY =  minY; offsetY <= maxY - rotMaxY; offsetY++)
                        {
                            if (TemplateFitsAtOffset(rotation, offsetX, offsetY, cells))
                            {
                                HashSet<(int, int)> matchedCells = new HashSet<(int, int)>();
                                foreach (var (rotX, rotY) in rotation)
                                {
                                    matchedCells.Add((rotX + offsetX, rotY + offsetY));
                                }
                                return (template, matchedCells);
                            }
                        }
                    }
                }
            }
            return (null, null);
        }

        public static List<(ShapeTemplate template, HashSet<(int, int)> cells)> FindAllShapeMatchesInRegion(
            HashSet<(int, int)> region)
        {
            var matches = new List<(ShapeTemplate, HashSet<(int, int)>)>();
            if (region.Count < 3)
                return matches;

            var marked = new HashSet<(int, int)>();
            foreach (var template in ShapeRegistry.Templates)
            {
                if (!template.MarksGroupCells || region.Count < template.Cells.Count)
                    continue;

                foreach (var rotation in template.Rotations)
                {
                    var cells = rotation.GetEnumerator();
                    if (!cells.MoveNext())
                        continue;

                    var (anchorX, anchorY) = cells.Current;
                    foreach (var (x, y) in region)
                    {
                        int offsetX = x - anchorX;
                        int offsetY = y - anchorY;
                        if (!TemplateFitsAtOffset(rotation, offsetX, offsetY, region))
                            continue;

                        foreach (var (dx, dy) in rotation)
                            marked.Add((offsetX + dx, offsetY + dy));
                    }
                }
            }

            if (marked.Count == 0)
                return matches;

            foreach (var cluster in FindClusters(marked))
            {
                var (template, _) = FindBestShapeMatchWithPosition(
                    cluster, LongestRun(cluster, 1, 0), LongestRun(cluster, 0, 1));
                if (template != null)
                    matches.Add((template, cluster));
            }
            return matches;
        }

        private static int LongestRun(HashSet<(int, int)> cells, int dx, int dy)
        {
            int longest = 0;
            foreach (var (x, y) in cells)
            {
                if (cells.Contains((x - dx, y - dy)))
                    continue;

                int length = 1;
                while (cells.Contains((x + dx * length, y + dy * length)))
                    length++;

                longest = Math.Max(longest, length);
            }
            return longest;
        }

        public static List<(Piece, int, int)> FindNearlyDamageable(Board board, HashSet<(int, int)> matchSet)
        {
            List<(Piece, int, int)> damageablePieces = new List<(Piece, int, int)>();
            (int dx, int dy)[] directions = { (1, 0), (-1, 0), (0, 1), (0, -1) };
            HashSet<Piece> addedPieces = new HashSet<Piece>();
            foreach (var (matchX, matchY)  in matchSet)
            {
                foreach (var (directionX, directionY) in directions)
                {
                    int newX = matchX + directionX;
                    int newY = matchY + directionY;

                    if (!BoardLogic.IsValidIndex(newX, newY, board))
                    {
                        continue;
                    }
                    
                    Piece piece = board.GetCell(newX, newY);
                    if (piece != null && piece.Flags.HasFlag(PieceFlags.DamageableByNeighbor) 
                                    && !addedPieces.Contains(piece) && !BoardLogic.IsPieceLocked(piece))
                    {
                        addedPieces.Add(piece);
                        damageablePieces.Add((piece, newX, newY));
                    }
                }
            }

            return damageablePieces;
        }

        public static List<OverlayPiece> FindNearlyDamageableOverlays(Board board, HashSet<(int, int)> matchSet)
        {
            List<OverlayPiece> damageableOverlays = new List<OverlayPiece>();
            (int damegableX, int damegableY)[] directions = { (1, 0), (-1, 0), (0, 1), (0, -1) };

            foreach (var (matchX, matchY) in matchSet)
            {
                foreach (var (directionX, directionY) in directions)
                {
                    int newX = matchX + directionX;
                    int newY = matchY + directionY;

                    if (!BoardLogic.IsValidIndex(newX, newY, board))
                    {
                        continue;
                    }

                    OverlayPiece overlayPiece = board.GetOverlayPieceAt(newX, newY);
                    if (overlayPiece != null && overlayPiece.Flags.HasFlag(PieceFlags.DamageableByNeighbor) && !damageableOverlays.Contains(overlayPiece))
                    {
                        damageableOverlays.Add(overlayPiece);
                    }
                }
            }
            return  damageableOverlays;
        }

        public static RocketDirection ResolveRocketDirection(HashSet<(int, int)> matchedCells)
        {
            return LongestRun(matchedCells, 1, 0) >= 4 ? RocketDirection.Horizontal : RocketDirection.Vertical;
        }
    }

    public static class OrganizationLogic
    {
        public static (int pieceId, int toX, int toY, int fromY)? FillOneDiagonalStep(Board board, IRandom random)
        {
            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    if (board.GetCell(x, y) != null)
                    {
                        continue;
                    }

                    if (!HasBlockedPathToTop(board, x, y))
                    {
                        continue;
                    }

                    int firstDx = random.Next(2) == 0 ? -1 : 1;
                    int secondDx = -firstDx;

                    Piece moved = TryDiagonalMove(board, x, y, firstDx) ?? TryDiagonalMove(board, x, y, secondDx);
                    if (moved != null)
                    {
                        return (moved.Id, x, y, y - 1);
                    }
                }
            }
            return null;
        }
        
        private static bool HasBlockedPathToTop(Board board, int x, int y)
        {
            for (int cy = y - 1; cy >= 0; cy--)
            {
                Piece piece = board.GetCell(x, cy);
                
                if (piece == null || BoardLogic.IsVoid(piece))
                {
                    continue;
                }
                
                if (!BoardLogic.IsPieceMoveable(piece) || BoardLogic.IsPieceLocked(piece))
                {
                    return true;
                }
            }
            return false;
        }
        
        private static Piece TryDiagonalMove(Board board, int targetX, int targetY, int dx)
        {
            int sourceX = targetX + dx;
            int sourceY = targetY - 1;
            if (!BoardLogic.IsValidIndex(sourceX, sourceY, board))
            {
                return null;
            }

            Piece source = board.GetCell(sourceX, sourceY);
            if (source == null || !BoardLogic.IsPieceMoveable(source) || BoardLogic.IsPieceLocked(source) || !BoardLogic.IsPieceCrossFillable(source))
            {
                return null;
            }

            board.SetCell(targetX, targetY, source);
            board.ClearCell(sourceX, sourceY);
            return source;
        }
        
        public static void FillAllEmptyCells(Board board, IRandom random)
        {
            for (int x = 0; x < board.Width; x++)
            {
                for (int y = 0; y < board.Height; y++)
                {
                    if (board.GetCell(x, y) != null)
                    {
                        continue;
                    }
                    PieceColor color = PickNonMatchingColor(board, x, y, random);
                    board.SetCell(x, y, new ColoredPiece(board.NextId(), color));
                }
            }
        }
        
        public static List<(int, int, int, int)> FillEmpties(Board board)
        {
            List<(int, int, int, int)> collectedMovement = new List<(int, int, int, int)>();
            
            for(int x = 0; x < board.Width; x++)
            {
                int segmentBottom = board.Height - 1;
                List<(Piece piece, int y)> collected = new List<(Piece, int)>(); 
                for(int y = board.Height - 1; y >= 0; y--)
                {
                    Piece piece = board.GetCell(x, y);
                    
                    if (piece == null || BoardLogic.IsVoid(piece))
                    {
                        continue;
                    }
                        
                    if(!BoardLogic.IsPieceMoveable(piece) || BoardLogic.IsPieceLocked(piece))
                    {
                        CompactSegment(board, x, segmentBottom, y + 1, collected, collectedMovement);
                        collected.Clear();
                        segmentBottom = y - 1;
                        continue;
                    }
                    collected.Add((piece, y));
                }
                CompactSegment(board, x, segmentBottom, 0, collected, collectedMovement);
            }
            return collectedMovement;
        }

        private static void CompactSegment(Board board, int x, int segmentBottom, int segmentTop,
            List<(Piece piece, int y)> collected, List<(int, int, int, int)> collectedMovement)
        {
            int writeY = segmentBottom;
            foreach (var (piece, y) in collected)
            {
                while (writeY >= segmentTop)
                {
                    Piece pieceCopy = board.GetCell(x, writeY);
                    if (pieceCopy == null || !BoardLogic.IsVoid(pieceCopy))
                    {
                        break;
                    }
                    writeY--;
                }

                if (writeY < segmentTop)
                {
                    break;
                }

                board.SetCell(x, writeY, piece);
                if (Math.Abs(y - writeY) > 0)
                    collectedMovement.Add((piece.Id, x, writeY, y));
                writeY--;
            }

            while (writeY >= segmentTop)
            {
                Piece piece = board.GetCell(x, writeY);
                if (!(piece != null && BoardLogic.IsVoid(piece)))
                {
                    board.SetCell(x, writeY, null);
                }
                writeY--;
            }
        }

        public static List<(int, PieceColor, int, int)> GetNewPieceToEmpty(Board board, IRandom random)
        {
            List<(int, PieceColor, int, int)> collectedMovement = new List<(int, PieceColor, int, int)>();
            for(int x = 0; x < board.Width; x++)
            {
                for(int y = 0; y < board.Height; y++)
                {
                    Piece piece = board.GetCell(x, y);
                    
                    if(piece == null)
                    {
                        PieceColor newPieceColor = board.Colors[random.Next(board.Colors.Count)];
                        Piece newPiece = new ColoredPiece(board.NextId(), newPieceColor);
                        board.SetCell(x, y, newPiece);
                        collectedMovement.Add((newPiece.Id, newPiece.Color, x, y));
                        continue;
                    }
                    
                    if (BoardLogic.IsVoid(piece))
                    {
                        continue;
                    }
                    
                    if (!BoardLogic.IsPieceMoveable(piece) || BoardLogic.IsPieceLocked(piece))
                    {
                        break;
                    }
                }
            }
            return collectedMovement;
        }
        
        private static bool CreatesMatchAt(Board board, int x, int y, PieceColor color)
        {
            if (x >= 2)
            {
                Piece left1 = board.GetCell(x - 1, y);
                Piece left2 = board.GetCell(x - 2, y);
                if (left1 != null && left1.Color == color && left2 != null && left2.Color == color)
                {
                    return true;
                }
            }

            if (y >= 2)
            {
                Piece up1 = board.GetCell(x, y - 1);
                Piece up2 = board.GetCell(x, y - 2);
                if (up1 != null && up1.Color == color && up2 != null && up2.Color == color)
                {
                    return true;
                }
            }

            if (CreatesSquareMatchAt(board, x, y, color))
            {
                return true;
            }
            
            return false;
        }

        private static bool CreatesSquareMatchAt(Board board, int x, int y, PieceColor color)
        {
            for (int blockX = x - 1; blockX <= x; blockX++)
            {
                for (int blockY = y - 1; blockY <= y; blockY++)
                {
                    if (SquareIsUniform(board, blockX, blockY, x, y, color))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        
        private static bool SquareIsUniform(Board board, int blockX, int blockY, int skipX, int skipY, PieceColor color)
        {
            for (int ox = 0; ox <= 1; ox++)
            {
                for (int oy = 0; oy <= 1; oy++)
                {
                    int cx = blockX + ox;
                    int cy = blockY + oy;

                    if (cx == skipX && cy == skipY)
                    {
                        continue;
                    }
                    if (!BoardLogic.IsValidIndex(cx, cy, board))
                    {
                        return false;
                    }

                    Piece piece = board.GetCell(cx, cy);
                    if (piece == null || piece.Color != color)
                    {
                        return false;
                    }
                }
            }
            return true;
        }
        
        private static PieceColor PickNonMatchingColor(Board board, int x, int y, IRandom random)
        {
            const int maxAttempts = 20;
            IReadOnlyList<PieceColor> colors = board.Colors;
            PieceColor color = colors[0];
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                color = colors[random.Next(colors.Count)];
                if (!CreatesMatchAt(board, x, y, color))
                {
                    break;
                }
            }
            return color;
        }
    }
    
    public static class SpecialActivationLogic
    {
        public static ActivationEffect GetAffectedCells(Board board, Piece piece, int x, int y, Piece partner, IRandom random, ITargetPriority targetPriority = null)
        {
            PieceKind kind = piece is RocketPiece ? PieceKind.Rocket
                : piece is SpecialPiece sp ? sp.Kind
                : PieceKind.Normal;

            ISpecialActivation activation = SpecialActivationRegistry.Get(kind);
            if (activation != null)
            {
                return activation.GetAffectedCells(board, piece, x, y, partner, random, targetPriority);
            }

            var cells = new List<(int x, int y, float timeMs)> { (x, y, 0f) };
            return new ActivationEffect { Cells = cells, FlightTarget = null };
        }
        
        public static List<(Piece oldPiece, Piece newPiece, int x, int y)> TransformMostCommonColorToKind(Board board, PieceKind kind, IRandom random)
        {
            var result = new List<(Piece oldPiece, Piece newPiece, int x, int y)>();
            PieceColor color = CellPatterns.GetMostCommonColor(board);
            if (color == PieceColor.Empty)
            {
                return result;
            }

            for (int cx = 0; cx < board.Width; cx++)
            {
                for (int cy = 0; cy < board.Height; cy++)
                {
                    Piece piece = board.GetCell(cx, cy);
                    if (piece == null || !BoardLogic.IsColorTargetable(piece) || piece.Color != color)
                    {
                        continue;
                    }

                    Piece newPiece = CreateSpecial(board, kind, random);
                    board.SetCell(cx, cy, newPiece);
                    result.Add((piece, newPiece, cx, cy));
                }
            }

            return result;
        }
        
        private static Piece CreateSpecial(Board board, PieceKind kind, IRandom random)
        {
            if (kind == PieceKind.Rocket)
            {
                RocketDirection direction = random.Next(2) == 0 ? RocketDirection.Horizontal : RocketDirection.Vertical;
                return new RocketPiece(board.NextId(), direction);
            }
            return new SpecialPiece(board.NextId(), kind);
        }
    }
    
    public static class MoveLogic
    {
        public static bool HasAvailableMove(Board board)
        {
            return FindAvailableSpecial(board) != null || FindAvailableMove(board) != null;
        }

        public static (int x, int y)? FindAvailableSpecial(Board board)
        {
            for (int y = 0; y < board.Height; y++)
            for (int x = 0; x < board.Width; x++)
            {
                Piece piece = board.GetCell(x, y);
                if (piece != null && piece.VisualType == PieceVisualType.Special && !BoardLogic.IsPieceLocked(piece))
                    return (x, y);
            }

            return null;
        }
        
        public static (int x1, int y1, int x2, int y2)? FindAvailableMove(Board board)
        {
            for (int x = 0; x < board.Width; x++)
            {
                for (int y = 0; y < board.Height; y++)
                {
                    if (IsValidSwap(board, x, y, x + 1, y))
                    {
                        return (x, y, x + 1, y);
                    }
                    if (IsValidSwap(board, x, y, x, y + 1))
                    {
                        return (x, y, x, y + 1);
                    }
                }
            }
            return null;
        }

        public static bool IsValidSwap(Board board, int x1, int y1, int x2, int y2)
        {
            var command = new SwapCommand(board, x1, y1, x2, y2);
            if (!command.Validate(board))
            {
                return false;
            }

            Piece first = board.GetCell(x1, y1);
            Piece second = board.GetCell(x2, y2);

            if (first != null && second != null
                              && (first.VisualType == PieceVisualType.Special
                                  || second.VisualType == PieceVisualType.Special))
            {
                return true;
            }

            // The board is stable before a swap, so any new match has to include one of the two swapped cells.
            // Every shape template contains a line of three or a 2x2 square, so checking around those two cells is enough.
            command.Execute();
            try
            {
                return HasMatchAt(board, x1, y1) || HasMatchAt(board, x2, y2);
            }
            finally
            {
                command.Undo();
            }
        }

        private static bool HasMatchAt(Board board, int x, int y)
        {
            Piece piece = board.GetCell(x, y);
            if (!BoardLogic.CanMatchAt(board, piece, x, y))
            {
                return false;
            }

            PieceColor color = piece.Color;
            if (1 + CountSameColor(board, x, y, 1, 0, color) + CountSameColor(board, x, y, -1, 0, color) >= 3)
            {
                return true;
            }
            if (1 + CountSameColor(board, x, y, 0, 1, color) + CountSameColor(board, x, y, 0, -1, color) >= 3)
            {
                return true;
            }

            for (int left = x - 1; left <= x; left++)
            {
                for (int top = y - 1; top <= y; top++)
                {
                    if (IsSameColor(board, left, top, color) && IsSameColor(board, left + 1, top, color)
                        && IsSameColor(board, left, top + 1, color) && IsSameColor(board, left + 1, top + 1, color))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static int CountSameColor(Board board, int x, int y, int stepX, int stepY, PieceColor color)
        {
            int count = 0;
            for (int cx = x + stepX, cy = y + stepY; IsSameColor(board, cx, cy, color); cx += stepX, cy += stepY)
            {
                count++;
            }
            return count;
        }

        private static bool IsSameColor(Board board, int x, int y, PieceColor color)
        {
            if (!BoardLogic.IsValidIndex(x, y, board))
            {
                return false;
            }

            Piece piece = board.GetCell(x, y);
            return BoardLogic.CanMatchAt(board, piece, x, y) && piece.Color == color;
        }
    }
    
    public static class ShuffleLogic
    {
        private const int MaxAttempts = 80;

        public static List<(int pieceId, int toX, int toY)> Shuffle(Board board, IRandom random)
        {
            List<(int x, int y)> positions = new List<(int, int)>();
            List<Piece> pieces = new List<Piece>();

            for (int x = 0; x < board.Width; x++)
            {
                for (int y = 0; y < board.Height; y++)
                {
                    Piece piece = board.GetCell(x, y);
                    if (piece != null && BoardLogic.IsPieceMoveable(piece) && !BoardLogic.IsPieceLocked(piece)
                        && !piece.Flags.HasFlag(PieceFlags.Collectable))
                    {
                        positions.Add((x, y));
                        pieces.Add(piece);
                    }
                }
            }

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                ShuffleListInPlace(pieces, random);

                for (int i = 0; i < positions.Count; i++)
                {
                    board.SetCell(positions[i].x, positions[i].y, pieces[i]);
                }

                bool createsMatch = MatchLogic.FindMatches(board).Count > 0;
                bool hasMove = MoveLogic.HasAvailableMove(board);

                if (!createsMatch && hasMove)
                {
                    break;
                }
            }

            var moves = new List<(int pieceId, int toX, int toY)>();
            for (int i = 0; i < positions.Count; i++)
            {
                moves.Add((pieces[i].Id, positions[i].x, positions[i].y));
            }
            return moves;
        }

        private static void ShuffleListInPlace(List<Piece> pieces, IRandom random)
        {
            for (int i = pieces.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (pieces[i], pieces[j]) = (pieces[j], pieces[i]);
            }
        }
    }
}
