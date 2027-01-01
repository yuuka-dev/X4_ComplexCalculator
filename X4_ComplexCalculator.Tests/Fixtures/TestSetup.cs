using Xunit;

// テーマと App の資源はプロセスで 1 つなので，テストのクラスを並べて動かさない
[assembly: CollectionBehavior(DisableTestParallelization = true)]
