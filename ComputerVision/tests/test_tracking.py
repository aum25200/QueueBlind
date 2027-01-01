import unittest
from tracking.centroid import CentroidTracker
from queue_zones.polygon import contains, count_in_zone


class TrackingTests(unittest.TestCase):
    def test_zone_and_tracking(self):
        tracker = CentroidTracker(max_distance=30, max_missed=1)
        first = tracker.update([(10, 10, 20, 30), (100, 10, 120, 30)])
        second = tracker.update([(12, 10, 22, 30)])
        self.assertEqual(first[0].id, second[0].id)
        self.assertEqual(count_in_zone(second, [(0, 0), (50, 0), (50, 50), (0, 50)]), 1)
        tracker.update([])
        tracker.update([])
        self.assertEqual(len(tracker.tracks), 0)

    def test_polygon(self):
        self.assertTrue(contains((5, 5), [(0, 0), (10, 0), (10, 10), (0, 10)]))
        self.assertFalse(contains((15, 5), [(0, 0), (10, 0), (10, 10), (0, 10)]))
        with self.assertRaises(ValueError):
            contains((0, 0), [])
