"""Add Traditional Poker bleed to a folder of Magic Set Editor PNG exports."""

import argparse
from pathlib import Path

from PIL import Image, ImageFilter


TRIM = (750, 1050)
BLEED = 36


def fill_mse_corners(image):
    # Include the antialiased fringe of MSE's white rounded-corner matte.
    # Even a single leftover pixel can become a line when the edge is extended.
    pixels = image.load()
    width, height = image.size
    limit = round(min(width, height) * 0.08)
    fringe = max(2, round(min(width, height) * 0.019))
    for x_origin, x_step in ((0, 1), (width - 1, -1)):
        for y_origin, y_step in ((0, 1), (height - 1, -1)):
            matte = Image.new("L", (limit, limit))
            for y in range(limit - fringe):
                source_y = y_origin + y * y_step
                if min(pixels[x_origin, source_y]) < 250:
                    break
                for x in range(limit - fringe):
                    if min(pixels[x_origin + x * x_step, source_y]) < 250:
                        break
                    matte.putpixel((x, y), 255)

            mask = matte.filter(ImageFilter.MaxFilter(2 * fringe + 1))
            if mask.getbbox() is None:
                continue
            for y in range(limit):
                for x in range(limit):
                    if not mask.getpixel((x, y)):
                        continue
                    # Continue the nearest straight edge through the missing corner.
                    sample_x, sample_y = x, y
                    if x >= y:
                        while sample_x < limit and mask.getpixel((sample_x, y)):
                            sample_x += 1
                    else:
                        while sample_y < limit and mask.getpixel((x, sample_y)):
                            sample_y += 1
                    pixels[x_origin + x * x_step, y_origin + y * y_step] = pixels[
                        x_origin + sample_x * x_step, y_origin + sample_y * y_step
                    ]


def extend_edges(card, sides, top_bottom):
    width, height = card.size
    full_width = width + 2 * sides
    with_sides = Image.new("RGB", (full_width, height))
    with_sides.paste(card, (sides, 0))
    for source_x, target_x in ((0, 0), (width - 1, sides + width)):
        edge = card.crop((source_x, 0, source_x + 1, height))
        with_sides.paste(edge.resize((sides, height)), (target_x, 0))

    output = Image.new("RGB", (full_width, height + 2 * top_bottom))
    output.paste(with_sides, (0, top_bottom))
    for source_y, target_y in ((0, 0), (height - 1, top_bottom + height)):
        edge = with_sides.crop((0, source_y, full_width, source_y + 1))
        output.paste(edge.resize((full_width, top_bottom)), (0, target_y))
    return output


def prepare_card(source):
    landscape = source.width > source.height
    if landscape:
        source = source.transpose(Image.Transpose.ROTATE_90)
    if abs(source.width / source.height - TRIM[0] / TRIM[1]) > 0.02:
        raise ValueError(f"Unexpected card proportions: {source.size}")
    rgba = source.convert("RGBA")
    card = Image.new("RGB", rgba.size, "white")
    card.paste(rgba, mask=rgba.getchannel("A"))
    fill_mse_corners(card)
    # Battle templates can put the defense value near the rounded corner.
    inset_x, inset_y = (17, 24) if landscape else (0, 0)
    size = (TRIM[0] - 2 * inset_x, TRIM[1] - 2 * inset_y)
    card = card.resize(size, Image.Resampling.LANCZOS)
    return extend_edges(card, BLEED + inset_x, BLEED + inset_y)


def exported_faces(path, image):
    # MSE places linked front and back renders beside a transparent divider.
    if " -- " in path.stem and "A" in image.getbands():
        alpha = image.getchannel("A")
        bounds = [
            x for x in range(image.width)
            if alpha.crop((x, 0, x + 1, image.height)).getbbox()
        ]
        if bounds:
            breaks = [(left + 1, right) for left, right in zip(bounds, bounds[1:]) if right > left + 1]
            if len(breaks) == 1:
                front_end, back_start = breaks[0]
                front, back = path.stem.split(" -- ", 1)
                for name, left, right in ((front, 0, front_end), (back, back_start, image.width)):
                    face = image.crop((left, 0, right, image.height))
                    yield f"{name}.png", face.crop(face.getchannel("A").getbbox())
                return
    yield path.name, image


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("exports", type=Path, help="Folder of original MSE PNG exports")
    parser.add_argument("output", type=Path, help="Folder for MPC PNGs")
    args = parser.parse_args()
    if args.exports.resolve() == args.output.resolve():
        parser.error("Choose a separate output folder to preserve your exports.")
    sources = sorted(args.exports.glob("*.png"))
    if not sources:
        parser.error("The export folder contains no PNGs.")
    args.output.mkdir(parents=True, exist_ok=True)
    count = 0
    for source in sources:
        with Image.open(source) as image:
            for name, face in exported_faces(source, image):
                prepare_card(face).save(args.output / name, dpi=(300, 300))
                count += 1
    print(f"Prepared {count} faces in {args.output}")


if __name__ == "__main__":
    main()
