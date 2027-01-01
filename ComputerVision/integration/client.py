import json
from datetime import datetime, timezone
from urllib.request import Request, urlopen


class QueueClient:
    def __init__(self, base_url, device_id, key):
        self.url = f"{base_url.rstrip('/')}/api/camera/{device_id}/observations"
        self.key = key

    def send(self, count, quality=0.8):
        data = json.dumps({"count": count, "quality": quality,
                           "observedAt": datetime.now(timezone.utc).isoformat()}).encode()
        request = Request(self.url, data=data, method="POST",
                          headers={"Content-Type": "application/json", "X-Device-Key": self.key})
        with urlopen(request, timeout=10) as response:
            return json.load(response)
