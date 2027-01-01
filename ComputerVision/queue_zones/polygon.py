def contains(point, polygon):
    if len(polygon) < 3:
        raise ValueError("A queue zone requires at least three vertices")
    x, y = point
    inside = False
    j = len(polygon) - 1
    for i, (xi, yi) in enumerate(polygon):
        xj, yj = polygon[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi) + xi:
            inside = not inside
        j = i
    return inside


def count_in_zone(tracks, polygon):
    # Bottom center approximates the point where a person meets the floor.
    return sum(contains(((t.box[0] + t.box[2]) / 2, t.box[3]), polygon) for t in tracks)
