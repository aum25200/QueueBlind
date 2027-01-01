from dataclasses import dataclass
from math import hypot


@dataclass
class Track:
    id: int
    box: tuple
    missed: int = 0

    @property
    def center(self):
        x1, y1, x2, y2 = self.box
        return ((x1 + x2) / 2, (y1 + y2) / 2)


class CentroidTracker:
    def __init__(self, max_distance=90, max_missed=8):
        self.max_distance = max_distance
        self.max_missed = max_missed
        self.tracks = {}
        self.next_id = 1

    def update(self, boxes):
        centers = [Track(0, b).center for b in boxes]
        pairs = sorted((hypot(t.center[0] - c[0], t.center[1] - c[1]), tid, i)
                       for tid, t in self.tracks.items() for i, c in enumerate(centers))
        used_tracks, used_boxes = set(), set()
        for distance, tid, i in pairs:
            if distance > self.max_distance or tid in used_tracks or i in used_boxes:
                continue
            self.tracks[tid].box = boxes[i]
            self.tracks[tid].missed = 0
            used_tracks.add(tid)
            used_boxes.add(i)
        for tid in list(self.tracks):
            if tid not in used_tracks:
                self.tracks[tid].missed += 1
                if self.tracks[tid].missed > self.max_missed:
                    del self.tracks[tid]
        for i, box in enumerate(boxes):
            if i not in used_boxes:
                self.tracks[self.next_id] = Track(self.next_id, box)
                self.next_id += 1
        return [t for t in self.tracks.values() if t.missed == 0]
