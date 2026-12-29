// 시드 → 「시드,맵 지문,맵 종류,중립 광산 수,대체 맵을 썼는가」 표를 만든다. 게임이 경기 시작 때 부르는 Prepare 를 그대로 부른다.
//   dotnet run -- <첫 시드> <개수> <MapTemplates 폴더>
using System;
using System.IO;
using Hexiege.Application;
using Hexiege.Domain;

/// <summary>대체 맵(폴백) 파일을 폴더에서 읽는다. 게임에서는 Unity 의 Resources 가 같은 파일을 읽는다.</summary>
sealed class FolderTemplates : IMapFallbackTemplateSource
{
    private readonly string _dir;
    public FolderTemplates(string dir) { _dir = dir; }
    public bool TryLoadCanonicalBytes(MapType mapType, out byte[] bytes, out string reason)
    {
        bytes = File.ReadAllBytes(Path.Combine(_dir, MapFallbackTemplateFactory.GetTemplateFileName(mapType)));
        reason = null;
        return true;
    }
}

static class Program
{
    static int Main(string[] a)
    {
        ulong first = ulong.Parse(a[0]); int count = int.Parse(a[1]);
        var maps = new MapPreparationUseCase(new FolderTemplates(a[2]));
        for (int i = 0; i < count; i++)
        {
            MapPreparationResult r = maps.Prepare(first + (ulong)i);
            if (!r.IsSucceeded) { Console.Error.WriteLine(r); return 1; }
            var d = r.Definition; Console.WriteLine($"{r.RootSeed}|{r.MapType}|" + string.Join("", System.Linq.Enumerable.Select(d.Tiles, t => ((int)t).ToString())) + "|" + string.Join(",", d.NeutralMines) + "|" + string.Join(",", System.Linq.Enumerable.Select(d.StartingMines, m => m.TileIndex)));
        }
        return 0;
    }
}
