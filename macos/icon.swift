import AppKit

let output = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "icon.png"
let size = 1024
let canvas = NSImage(size: NSSize(width: size, height: size))
canvas.lockFocusFlipped(false)
NSColor.clear.setFill()
NSRect(x: 0, y: 0, width: size, height: size).fill()

let background = NSBezierPath(roundedRect: NSRect(x: 32, y: 32, width: 960, height: 960),
                              xRadius: 214, yRadius: 214)
NSColor(srgbRed: 0.043, green: 0.047, blue: 0.063, alpha: 1).setFill()
background.fill()

let accent = NSColor(srgbRed: 1, green: 0.506, blue: 0.298, alpha: 1)
let eyeWidth: CGFloat = 268
let eyeHeight: CGFloat = 430
let gap: CGFloat = 128
let left = (CGFloat(size) - (eyeWidth * 2 + gap)) / 2
let top = (CGFloat(size) - eyeHeight) / 2

for side in 0...1 {
    let x = left + CGFloat(side) * (eyeWidth + gap)
    let shape = NSBezierPath(roundedRect: NSRect(x: x, y: top, width: eyeWidth, height: eyeHeight),
                             xRadius: eyeWidth / 2, yRadius: eyeWidth / 2)
    NSColor.white.setFill()
    shape.fill()

    let pupil = eyeWidth * 0.72
    let px = x + (eyeWidth - pupil) / 2 + 40
    let py = top + (eyeHeight - pupil) / 2
    NSColor(srgbRed: 0.043, green: 0.047, blue: 0.063, alpha: 1).setFill()
    NSBezierPath(ovalIn: NSRect(x: px, y: py, width: pupil, height: pupil)).fill()

    accent.setFill()
    NSBezierPath(ovalIn: NSRect(x: px + pupil * 0.5, y: py + pupil * 0.32,
                                width: pupil * 0.26, height: pupil * 0.26)).fill()
}

canvas.unlockFocus()

guard let tiff = canvas.tiffRepresentation,
      let bitmap = NSBitmapImageRep(data: tiff),
      let png = bitmap.representation(using: .png, properties: [:]) else {
    exit(1)
}

try png.write(to: URL(fileURLWithPath: output))
