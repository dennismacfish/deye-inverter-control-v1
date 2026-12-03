using System;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.BuySellStrategies
{
    /// <summary>
    /// Class <c>PricePoint</c> represents the price, energy available and energy 
    /// sold at a 5 minute interval represented by index (into the array of intervals for the day).
    /// </summary>
    public record PricePoint
    {
        public int Index { get; init; }
        private float Price { get; init; }
        public float? ContributionToRange { get; set; }

        public float NormalizedPrice { get { return (float)Math.Round(Price, 1); } }

        /// <summary>
        /// Initializes a price point with its interval index and price.
        /// </summary>
        /// <param name="index">The interval index at which the price applies.</param>
        /// <param name="price">The estimated sell price associated with the interval.</param>
        public PricePoint(int index, float price)
        {
            Index = index;
            Price = price;
            ContributionToRange = null;
        }
    }

    /// <summary>
    /// Class <c>IndexRange</c> represents a contiguous list of 5 minute intervels that have
    /// effectively the same estimated sell price. (within a tolerance)
    /// </summary>
    public record IndexRange
    {      
        public int StartIndex 
        { 
            get { return PricePoints[0].Index; } 
        }

        public int EndIndex
        {
            get { return PricePoints[PricePoints.Count-1].Index; }
        }
        
        internal List<PricePoint> PricePoints;

        /// <summary>
        /// Initializes an index range and registers each contained price point in the supplied dictionary.
        /// The dictionary can then be used to locate this IndexRange using any of the contained price point index values.
        /// </summary>
        /// <param name="pricePoints">The price points contained in this range.</param>
        /// <param name="dictionary">The dictionary used to associate each point index with this range.</param>
        public IndexRange(List<PricePoint> pricePoints, Dictionary<int, IndexRange>? dictionary = null)
        {
            PricePoints = pricePoints;
            if (dictionary is not null)
                foreach (PricePoint point in PricePoints)
                    dictionary.Add(point.Index, this);
        } 
    }

    /// <summary>
    /// Class <c>PriceIndexRange</c> represents all IndexRange objects that have
    /// effectively the same estimated sell price. (within a tolerance)
    /// </summary>
    public record PriceIndexRange
    {
        private float? _price = null;
        public float Price { get { return _price ?? 0.0f; } }
        internal List<IndexRange> IndexRanges { get; init; }

        /// <summary>
        /// Initializes a price index range with a price and its associated list of index ranges.
        /// </summary>
        /// <param name="price">The normalized price represented by this range.</param>
        /// <param name="indexRanges">All index ranges at this price.</param>
        internal PriceIndexRange(float price, List<IndexRange> indexRanges)
        {
            _price = price;
            IndexRanges = indexRanges;
        }
    }

    /// <summary>
    /// Class <c>PriceGroups</c> provides functions that sort and group PricePoints
    /// in preparation for selling at the price points in price priority order.
    /// </summary>
    internal class PriceGroups
    {
        /// <summary>
        /// Builds normalized price ranges and sequential index ranges from candidate price points.
        /// </summary>
        /// <param name="candidatePoints">The price points to group and range.</param>
        /// <param name="dictionary">The dictionary that maps point indexes to their index ranges.</param>
        /// <returns>A list of price index ranges containing the supplied candidate points.</returns>
        internal static List<PriceIndexRange> BuildPriceIndexRanges(
            List<PricePoint> candidatePoints, Dictionary<int, IndexRange>? dictionary = null)
        {
            List<PriceIndexRange> priceIndexRanges = new List<PriceIndexRange>();

            // Create sub-lists of points with the same price within a tolerance
            List<List<PricePoint>> pricePointGroups = FindPricePointGroups(candidatePoints, 1.5);

            // each of the following sub-lists have logically the same price (by tolerance)
            foreach (List<PricePoint> list in pricePointGroups)
            {
                // sort the points with similar prices by index
                // this allows detection of price point ranges
                list.Sort((x, y) => x.Index.CompareTo(y.Index));
                List<IndexRange> sequential = new List<IndexRange>();

                float normalizedPrice = 0.0f;

                List<PricePoint> pointsInRange = new List<PricePoint>();

                foreach (PricePoint point in list)
                {
                    // first point initialize
                    if (pointsInRange.Count == 0)
                    {
                        normalizedPrice = point.NormalizedPrice;
                    }
                    else
                    {
                        // record the highest price in this PriceIndexRange
                        if (point.NormalizedPrice > normalizedPrice)
                            normalizedPrice = point.NormalizedPrice;
                        
                        // detect non-contiguous point, create a new range and start a new list
                        if (point.Index != pointsInRange.Last().Index + 1)
                        {
                            sequential.Add(new IndexRange(pointsInRange, dictionary));
                            pointsInRange = new List<PricePoint>();
                        }
                    }
                    pointsInRange.Add(point);
                }
                if (pointsInRange.Count > 0)
                    sequential.Add(new IndexRange(pointsInRange, dictionary));
                priceIndexRanges.Add(new PriceIndexRange(normalizedPrice, sequential));
            }
            return priceIndexRanges;
        }

        private static List<List<PricePoint>> FindPricePointGroups(
            List<PricePoint> candidatePoints,
            double groupTollerance
        )
        {
            List<List<PricePoint>> pricePointGroups = new List<List<PricePoint>>();
            double? minPrice = null;
            List<PricePoint>? currentList = null;
            foreach (PricePoint point in candidatePoints)
            {
                if (minPrice is null || point.NormalizedPrice <= minPrice || currentList is null)
                {
                    currentList = new List<PricePoint>();
                    pricePointGroups.Add(currentList);
                    minPrice = point.NormalizedPrice - groupTollerance;
                }
                currentList.Add(point);
            }

            return pricePointGroups;
        }

        /// <summary>
        /// Gets sell-price points sorted by normalized price in descending order; then interval index in ascending order.
        /// </summary>
        /// <param name="minSellPrice">The minimum sell price to include.</param>
        /// <param name="intervals">The energy intervals containing sell prices.</param>
        /// <returns>The qualifying price points in the required sort order.
        /// List is sorted descending by NormalizedPrice then Ascending by index within NormalizedPrice
        /// </returns>
        internal static List<PricePoint> GetSortedSellPricePoints(float minSellPrice, EnergyInterval[] intervals)
        {
            List<PricePoint> pricePoints = new List<PricePoint>();
            for (int i = 0; i < intervals.Length; i++)
            {
                // search for prices that are the same in cents
                // Only consider +ve prices
                if (-intervals[i].SellPrice >= minSellPrice)
                    pricePoints.Add(new PricePoint(i, (float)-intervals[i].SellPrice));
            }
            var sortedList = pricePoints
                .OrderByDescending(p => p.NormalizedPrice)
                .ThenBy(p => p.Index) // Secondary key (ascending)
                .ToList();
            return sortedList;
        }
    }
}
