from pathlib import Path


class YoloDetector:
    """Detect people only. Weights must be provisioned locally."""
    def __init__(self, weights: str):
        if not Path(weights).is_file():
            raise FileNotFoundError(f"Provide local YOLO weights: {weights}")
        from ultralytics import YOLO
        self.model = YOLO(weights)

    def detect(self, frame):
        result = self.model.predict(frame, classes=[0], conf=0.35, verbose=False)[0]
        if result.boxes is None:
            return []
        return [tuple(map(float, box)) for box in result.boxes.xyxy.cpu().tolist()]
