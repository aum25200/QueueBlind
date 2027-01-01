import argparse
import json
import os
import time
from tracking.centroid import CentroidTracker
from queue_zones.polygon import count_in_zone
from integration.client import QueueClient


def main():
    parser = argparse.ArgumentParser(description="Privacy-conscious queue counting")
    parser.add_argument("--video", help="Local video path or camera index")
    parser.add_argument("--weights", help="Local YOLO weights file")
    parser.add_argument("--synthetic", action="store_true", help="Generate deterministic test boxes")
    parser.add_argument("--zone", default="[[0,0],[640,0],[640,480],[0,480]]",
                        help="Polygon in frame pixels as JSON")
    parser.add_argument("--frames", type=int, default=100)
    parser.add_argument("--interval", type=float, default=10)
    parser.add_argument("--send", action="store_true")
    args = parser.parse_args()
    zone = json.loads(args.zone)
    if len(zone) < 3:
        parser.error("Zone needs at least three vertices")
    if not args.synthetic and (not args.video or not args.weights):
        parser.error("Provide --video and --weights or use --synthetic")
    client = None
    if args.send:
        client = QueueClient(os.environ["QUEUEBLIND_API"], os.environ["QUEUEBLIND_DEVICE_ID"],
                             os.environ["QUEUEBLIND_DEVICE_KEY"])
    capture = detector = None
    if not args.synthetic:
        import cv2
        from detector.yolo import YoloDetector
        detector = YoloDetector(args.weights)
        capture = cv2.VideoCapture(int(args.video) if args.video.isdigit() else args.video)
        if not capture.isOpened():
            raise RuntimeError("Cannot open video source")
    tracker = CentroidTracker()
    last_sent = float("-inf")
    try:
        for i in range(args.frames):
            if args.synthetic:
                boxes = [(50 + j * 60 + i % 5, 80, 80 + j * 60 + i % 5, 180)
                         for j in range(4)]
            else:
                ok, frame = capture.read()
                if not ok:
                    break
                boxes = detector.detect(frame)
            count = count_in_zone(tracker.update(boxes), zone)
            if i % 10 == 0:
                print(json.dumps({"frame": i, "people": count}), flush=True)
            if client and time.monotonic() - last_sent >= args.interval:
                client.send(count, 0.6 if args.synthetic else 0.8)
                last_sent = time.monotonic()
            if args.synthetic and client:
                time.sleep(min(args.interval, 1))
    finally:
        if capture:
            capture.release()


if __name__ == "__main__":
    main()
