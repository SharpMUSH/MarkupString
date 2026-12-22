namespace MarkupString.Layout;

/// <summary>
/// A directed graph placed in layers, the way Graphviz's dot and Mermaid place a flowchart: every node one layer past
/// the nodes that lead to it, the edges that would close a loop set aside, and each layer ordered to cross as few
/// edges as it can. A page and a terminal draw from the same plan, so they never place a graph differently.
/// </summary>
public sealed class GraphPlan
{
	/// <summary>One place in a layer: a node, or a point a long edge passes through.</summary>
	/// <param name="Node">The node's index, or -1 for a point of a long edge.</param>
	/// <param name="Edge">For a point of a long edge, the edge's index; -1 for a node.</param>
	/// <param name="Layer">The layer it is in.</param>
	public readonly record struct Slot(int Node, int Edge, int Layer)
	{
		public bool IsNode => Node >= 0;
	}

	/// <summary>An edge as it runs through the layers.</summary>
	/// <param name="Edge">The edge's index.</param>
	/// <param name="Points">Each (layer, position) it passes, from the node it leaves to the node it reaches.</param>
	public sealed record Route(int Edge, IReadOnlyList<(int Layer, int Position)> Points);

	private GraphPlan(List<List<Slot>> layers, int[] layerOf, int[] order, List<Route> routes, List<int> back)
	{
		Layers = layers;
		LayerOf = layerOf;
		Order = order;
		Routes = routes;
		Back = back;
	}

	/// <summary>The layers, first to last, each in its order.</summary>
	public List<List<Slot>> Layers { get; }

	/// <summary>The layer of each node.</summary>
	public int[] LayerOf { get; }

	/// <summary>The nodes in reading order: the start nodes, then what they lead to, breadth first, then the rest.</summary>
	public int[] Order { get; }

	/// <summary>The edges drawn forward, each with its route.</summary>
	public List<Route> Routes { get; }

	/// <summary>The edges that lead back to a node before them, which close a loop: told, never drawn.</summary>
	public List<int> Back { get; }

	/// <summary>Plans a graph of <paramref name="count"/> nodes.</summary>
	/// <param name="count">How many nodes.</param>
	/// <param name="edges">Each edge as (from, to), by node index.</param>
	/// <param name="start">The nodes placed and read first.</param>
	public static GraphPlan Of(int count, IReadOnlyList<(int From, int To)> edges, IReadOnlyList<int> start)
	{
		var outgoing = Enumerable.Range(0, count).Select(_ => new List<int>()).ToArray();
		var incoming = new int[count];
		for (var e = 0; e < edges.Count; e++)
		{
			outgoing[edges[e].From].Add(e);
			incoming[edges[e].To]++;
		}

		var order = ReadingOrder(count, edges, outgoing, incoming, start);
		var rank = new int[count];
		for (var i = 0; i < order.Length; i++) rank[order[i]] = i;

		var back = BackEdges(count, edges, outgoing, order);
		var layerOf = Layering(count, edges, back, order);

		// Every edge drawn forward, a point in each layer it crosses.
		var layers = new List<List<Slot>>();
		var deepest = count == 0 ? 0 : layerOf.Max();
		for (var l = 0; l <= deepest; l++) layers.Add([]);
		foreach (var node in order) layers[layerOf[node]].Add(new Slot(node, -1, layerOf[node]));

		var forward = new List<int>();
		for (var e = 0; e < edges.Count; e++)
			if (!back.Contains(e) && edges[e].From != edges[e].To) forward.Add(e);
		forward.Sort((a, b) => rank[edges[a].From] != rank[edges[b].From] ? rank[edges[a].From].CompareTo(rank[edges[b].From]) : rank[edges[a].To].CompareTo(rank[edges[b].To]));
		foreach (var e in forward)
			for (var l = layerOf[edges[e].From] + 1; l < layerOf[edges[e].To]; l++) layers[l].Add(new Slot(-1, e, l));

		Untangle(layers, edges, forward, layerOf);

		var position = new Dictionary<Slot, int>();
		for (var l = 0; l < layers.Count; l++)
			for (var p = 0; p < layers[l].Count; p++) position[layers[l][p]] = p;

		var routes = new List<Route>(forward.Count);
		foreach (var e in forward)
		{
			var points = new List<(int, int)> { (layerOf[edges[e].From], position[new Slot(edges[e].From, -1, layerOf[edges[e].From])]) };
			for (var l = layerOf[edges[e].From] + 1; l < layerOf[edges[e].To]; l++) points.Add((l, position[new Slot(-1, e, l)]));
			points.Add((layerOf[edges[e].To], position[new Slot(edges[e].To, -1, layerOf[edges[e].To])]));
			routes.Add(new Route(e, points));
		}

		return new GraphPlan(layers, layerOf, order, routes, [.. back.Order()]);
	}

	private static int[] ReadingOrder(int count, IReadOnlyList<(int From, int To)> edges, List<int>[] outgoing, int[] incoming, IReadOnlyList<int> start)
	{
		var seen = new bool[count];
		var order = new List<int>(count);
		var queue = new Queue<int>();

		void Seed(int node)
		{
			if (seen[node]) return;
			seen[node] = true;
			queue.Enqueue(node);
		}

		void Drain()
		{
			while (queue.TryDequeue(out var at))
			{
				order.Add(at);
				foreach (var e in outgoing[at]) Seed(edges[e].To);
			}
		}

		// Every start node is read before anything one of them leads to.
		foreach (var node in start) Seed(node);
		Drain();
		for (var node = 0; node < count; node++)
			if (incoming[node] == 0)
			{
				Seed(node);
				Drain();
			}
		for (var node = 0; node < count; node++)
		{
			Seed(node);
			Drain();
		}
		return [.. order];
	}

	/// <summary>The edges a depth-first walk in reading order finds leading back to a node still on its path.</summary>
	private static HashSet<int> BackEdges(int count, IReadOnlyList<(int From, int To)> edges, List<int>[] outgoing, int[] order)
	{
		var back = new HashSet<int>();
		var state = new byte[count]; // 0 unseen, 1 on the path, 2 done
		var stack = new Stack<(int Node, int Next)>();
		foreach (var root in order)
		{
			if (state[root] != 0) continue;
			stack.Push((root, 0));
			state[root] = 1;
			while (stack.Count > 0)
			{
				var (node, next) = stack.Pop();
				var leaving = outgoing[node];
				if (next >= leaving.Count)
				{
					state[node] = 2;
					continue;
				}

				stack.Push((node, next + 1));
				var e = leaving[next];
				var to = edges[e].To;
				if (state[to] == 1) back.Add(e);
				else if (state[to] == 0)
				{
					state[to] = 1;
					stack.Push((to, 0));
				}
			}
		}

		return back;
	}

	/// <summary>Each node's layer: one past the deepest node leading to it, over the edges drawn forward.</summary>
	private static int[] Layering(int count, IReadOnlyList<(int From, int To)> edges, HashSet<int> back, int[] order)
	{
		var layer = new int[count];
		var waiting = new int[count];
		var leaving = Enumerable.Range(0, count).Select(_ => new List<int>()).ToArray();
		for (var e = 0; e < edges.Count; e++)
		{
			if (back.Contains(e) || edges[e].From == edges[e].To) continue;
			waiting[edges[e].To]++;
			leaving[edges[e].From].Add(edges[e].To);
		}

		var ready = new Queue<int>(order.Where(node => waiting[node] == 0));
		while (ready.TryDequeue(out var node))
			foreach (var to in leaving[node])
			{
				layer[to] = Math.Max(layer[to], layer[node] + 1);
				if (--waiting[to] == 0) ready.Enqueue(to);
			}
		return layer;
	}

	/// <summary>Orders each layer by where its neighbours sit, sweeping down and up a few times, to cross fewer edges.</summary>
	private static void Untangle(List<List<Slot>> layers, IReadOnlyList<(int From, int To)> edges, List<int> forward, int[] layerOf)
	{
		// Each slot's neighbours in the layer above and the layer below.
		var above = new Dictionary<Slot, List<Slot>>();
		var below = new Dictionary<Slot, List<Slot>>();
		void Link(Slot upper, Slot lower)
		{
			(below.TryGetValue(upper, out var down) ? down : below[upper] = []).Add(lower);
			(above.TryGetValue(lower, out var up) ? up : above[lower] = []).Add(upper);
		}

		foreach (var e in forward)
		{
			var chain = new List<Slot> { new(edges[e].From, -1, layerOf[edges[e].From]) };
			for (var l = layerOf[edges[e].From] + 1; l < layerOf[edges[e].To]; l++) chain.Add(new Slot(-1, e, l));
			chain.Add(new Slot(edges[e].To, -1, layerOf[edges[e].To]));
			for (var i = 0; i + 1 < chain.Count; i++) Link(chain[i], chain[i + 1]);
		}

		for (var sweep = 0; sweep < 4; sweep++)
		{
			for (var l = 1; l < layers.Count; l++) Sort(layers[l], layers[l - 1], above);
			for (var l = layers.Count - 2; l >= 0; l--) Sort(layers[l], layers[l + 1], below);
		}

		static void Sort(List<Slot> layer, List<Slot> beside, Dictionary<Slot, List<Slot>> neighbours)
		{
			var at = new Dictionary<Slot, int>();
			for (var i = 0; i < beside.Count; i++) at[beside[i]] = i;
			var keyed = layer.Select((slot, index) =>
			{
				var linked = neighbours.TryGetValue(slot, out var list) ? list.Where(at.ContainsKey).Select(n => at[n]).ToList() : [];
				return (Slot: slot, Key: linked.Count == 0 ? index : linked.Average(), Index: index);
			}).OrderBy(item => item.Key).ThenBy(item => item.Index).Select(item => item.Slot).ToList();
			layer.Clear();
			layer.AddRange(keyed);
		}
	}

	/// <summary>
	/// The centre of each slot along its layer, given each slot's breadth and the space between two: each layer laid
	/// out in order, then pulled toward the slots it is linked to in the layer before, never closer than the gap.
	/// </summary>
	public double[][] Centres(Func<Slot, double> breadth, double gap)
	{
		var centres = new double[Layers.Count][];
		for (var l = 0; l < Layers.Count; l++)
		{
			var layer = Layers[l];
			centres[l] = new double[layer.Count];
			var x = 0.0;
			for (var p = 0; p < layer.Count; p++)
			{
				var size = breadth(layer[p]);
				centres[l][p] = x + size / 2;
				x += size + gap;
			}
		}

		// Each slot wants to sit at the average of what it is joined to in the layer before (going down) and after
		// (coming back up); place each layer left to right, as close to that as the gap lets.
		var parents = new Dictionary<(int, int), List<(int, int)>>();
		var children = new Dictionary<(int, int), List<(int, int)>>();
		foreach (var route in Routes)
			for (var i = 1; i < route.Points.Count; i++)
			{
				(parents.TryGetValue(route.Points[i], out var up) ? up : parents[route.Points[i]] = []).Add(route.Points[i - 1]);
				(children.TryGetValue(route.Points[i - 1], out var down) ? down : children[route.Points[i - 1]] = []).Add(route.Points[i]);
			}

		void Pull(int l, Dictionary<(int, int), List<(int, int)>> toward)
		{
			var layer = Layers[l];
			if (layer.Count == 0) return;
			var wanted = new double[layer.Count];
			for (var p = 0; p < layer.Count; p++)
				wanted[p] = toward.TryGetValue((l, p), out var from) ? from.Average(f => centres[f.Item1][f.Item2]) : centres[l][p];
			var edge = double.NegativeInfinity;
			for (var p = 0; p < layer.Count; p++)
			{
				var half = breadth(layer[p]) / 2;
				var x = Math.Max(wanted[p], edge + half);
				centres[l][p] = x;
				edge = x + half + gap;
			}
			// Slide the whole layer back if it overshot where it wanted to be on average.
			var shift = Enumerable.Range(0, layer.Count).Average(p => wanted[p] - centres[l][p]);
			if (shift < 0) for (var p = 0; p < layer.Count; p++) centres[l][p] += shift;
		}

		for (var pass = 0; pass < 2; pass++)
		{
			for (var l = 1; l < Layers.Count; l++) Pull(l, parents);
			for (var l = Layers.Count - 2; l >= 0; l--) Pull(l, children);
		}

		// Nothing left of zero.
		var least = double.PositiveInfinity;
		for (var l = 0; l < Layers.Count; l++)
			for (var p = 0; p < Layers[l].Count; p++) least = Math.Min(least, centres[l][p] - breadth(Layers[l][p]) / 2);
		if (double.IsFinite(least))
			for (var l = 0; l < Layers.Count; l++)
				for (var p = 0; p < Layers[l].Count; p++) centres[l][p] -= least;
		return centres;
	}
}
