using System;
using System.Collections.Generic;
using System.Text;

namespace InverterAccessService.AnalysisUtilities
{
    internal record PricePoint
    {
        public int Index { get; init; }
        public float Price { get; init; }
        public float EnergyAvailable_kWh { get; set; }
        public float EnergySold_kWh { get; set; }

        public float NormalizedPrice { get { return (float)Math.Round(Price, 1); } }

        public PricePoint(int index, float price)
        {
            Index = index;
            Price = price;
            EnergyAvailable_kWh = 0.0f;
            EnergySold_kWh = 0.0f;
        }
    }

    internal record IndexRange
    {
        
        public int StartIndex 
        { 
            get { return PricePoints[0].Index; } 
        }

        public int EndIndex
        {
            get { return PricePoints[PricePoints.Count-1].Index; }
        }
        
        public float TotalEnergyAvailable_kWh
        {
            get 
            {
                float total = 0.0f;
                foreach (PricePoint point in PricePoints)
                    total += point.EnergyAvailable_kWh;
                return total;
            }
        }

        public float TotalEnergySold_kWh
        {
            get
            {
                float total = 0.0f;
                foreach (PricePoint point in PricePoints)
                    total += point.EnergySold_kWh;
                return total;
            }
        }
        internal List<PricePoint> PricePoints;

        public IndexRange(List<PricePoint> pricePoints, Dictionary<int, IndexRange> dictionary)
        {
            PricePoints = pricePoints;
            foreach (PricePoint point in PricePoints)
                dictionary.Add(point.Index, this);
        }       
    }

    internal record PriceIndexRange
    {
        private float? _price = null;
        public float Price { get { return _price ?? 0.0f; } }
        internal List<IndexRange> IndexRanges { get; init; }

        internal PriceIndexRange(float price, List<IndexRange> indexRanges)
        {
            _price = price;
            IndexRanges = indexRanges;
        }

        internal void AddIndexRange(float price, IndexRange indexRange)
        {
            if (_price is null)
                _price = price;
            IndexRanges.Add(indexRange);
        }
    }

    internal class PriceGroups
    {
        internal static List<PriceIndexRange> BuildPriceIndexRanges(
            List<PricePoint> candidatePoints, Dictionary<int, IndexRange> dictionary)
        {
            List<PriceIndexRange> priceIndexRanges = new List<PriceIndexRange>();

            // Create sub-lists of points with the same price within a tolerance
            List<List<PricePoint>> pricePointGroups = FindPricePointGroups(candidatePoints, 1.0);

            // each of the following sub-lists have logically the same price (by tolerance)
            foreach (List<PricePoint> list in pricePointGroups)
            {
                // sort the points with similar prices by index
                // this allows detection of price point ranges
                list.Sort((x, y) => x.Index.CompareTo(y.Index));
                List<IndexRange> sequential = new List<IndexRange>();

                int lastIndex = -1;
                float normalizedPrice = 0.0f;

                List<PricePoint> pointsInRange = new List<PricePoint>();

                foreach (PricePoint point in list)
                {
                    if (lastIndex == -1)
                    {
                        lastIndex = point.Index;
                        normalizedPrice = point.NormalizedPrice;
                        pointsInRange.Add(point);
                    }
                    else
                    {
                        if (point.Index == lastIndex + 1)
                        {
                            lastIndex = point.Index;
                            pointsInRange.Add(point);
                        }
                        else
                        {
                            sequential.Add(new IndexRange(pointsInRange, dictionary));
                            lastIndex = point.Index;
                            pointsInRange = new List<PricePoint>();
                            pointsInRange.Add(point);
                        }
                    }
                }
                if (lastIndex > -1)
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



        // List is sorted descending by NormalizedPrice then Ascending by index within NormalizedPrice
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
