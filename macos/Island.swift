import AppKit
import Carbon.HIToolbox

final class IslandPanel: NSPanel {
    override var canBecomeKey: Bool { true }
    override var canBecomeMain: Bool { false }
    var onEscape: (() -> Void)?

    override func keyDown(with event: NSEvent) {
        if event.keyCode == 53 {
            onEscape?()
            return
        }
        super.keyDown(with: event)
    }

    override func cancelOperation(_ sender: Any?) {
        onEscape?()
    }
}

final class RootView: NSView {
    static let width: CGFloat = 636
    static let height: CGFloat = 386
    static let pillW: CGFloat = 192
    static let pillH: CGFloat = 40

    let state: State
    let eyes = EyesView()
    let clock = NSTextField(labelWithString: "")
    let content = NSView()
    let header = NSView()
    let host = NSView()
    let footer = NSView()

    var refreshPage: (() -> Void)?
    var onClose: (() -> Void)?
    var onPin: (() -> Void)?
    var onAccent: ((Int) -> Void)?
    var onQuit: (() -> Void)?

    private var expression = ""
    private var displayField: NSTextField?
    private var taskField: NSTextField?
    private var updateStatus: NSTextField?

    var progress: CGFloat = 0 {
        didSet { needsLayout = true }
    }

    var accent: NSColor {
        Palette.accents[min(3, max(0, state.settings.accent))]
    }

    init(state: State) {
        self.state = state
        super.init(frame: NSRect(x: 0, y: 0, width: RootView.width, height: RootView.height))
        wantsLayer = true

        clock.font = NSFont.monospacedDigitSystemFont(ofSize: 14, weight: .semibold)
        clock.textColor = Palette.white
        clock.alignment = .center
        clock.isBordered = false
        clock.drawsBackground = false
        clock.isEditable = false
        clock.isSelectable = false

        addSubview(eyes)
        addSubview(clock)

        content.frame = NSRect(x: 0, y: 0, width: RootView.width, height: RootView.height)
        addSubview(content)
        content.addSubview(header)
        content.addSubview(host)
        content.addSubview(footer)

        eyes.accent = accent
        buildHeader()
        show(0)
    }

    required init?(coder: NSCoder) {
        fatalError("init(coder:) is not supported")
    }

    override var isFlipped: Bool { true }

    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    override func layout() {
        super.layout()
        let p = progress
        let w = RootView.pillW + (RootView.width - RootView.pillW) * p
        let x = (RootView.width - w) / 2
        eyes.frame = NSRect(x: x + 12 + 10 * p, y: 9 + 10 * p, width: 44, height: 22)
        clock.frame = NSRect(x: x + 62, y: 10 + 10 * p, width: 118, height: 20)
        eyes.alphaValue = max(0, 1 - p * 3)
        clock.alphaValue = max(0, 1 - p * 3)
        content.alphaValue = min(1, max(0, (p - 0.2) / 0.8))
        content.isHidden = p < 0.05
        header.frame = NSRect(x: 0, y: 0, width: RootView.width, height: 62)
        host.frame = NSRect(x: 16, y: 62, width: 604, height: 248)
        footer.frame = NSRect(x: 0, y: 322, width: RootView.width, height: 64)
        needsDisplay = true
    }

    override func draw(_ dirtyRect: NSRect) {
        let p = progress
        let w = RootView.pillW + (RootView.width - RootView.pillW) * p
        let h = RootView.pillH + (RootView.height - RootView.pillH) * p
        let rect = NSRect(x: (RootView.width - w) / 2, y: 0, width: w, height: h)
        let radius = 20 + 12 * p
        let path = NSBezierPath(roundedRect: rect, xRadius: radius, yRadius: radius)
        let gradient = NSGradient(starting: NSColor.hex("121215"), ending: NSColor.hex("09090B"))
        gradient?.draw(in: path, angle: -90)
        NSColor.hex("3A3A3E").setStroke()
        path.lineWidth = 1
        path.stroke()
    }

    func refreshDynamic() {
        let formatter = DateFormatter()
        formatter.dateFormat = state.settings.clock24 ? "HH:mm" : "h:mm"
        clock.stringValue = formatter.string(from: Date())
        refreshPage?()
    }

    // MARK: - Header

    func buildHeader() {
        header.subviews.forEach { $0.removeFromSuperview() }

        let brand = label("ORBIT", 15, Palette.white, .bold)
        brand.frame = NSRect(x: 24, y: 13, width: 120, height: 20)
        header.addSubview(brand)

        let subtitle = label(state.pinned ? "Pinned open" : "Hover the top edge", 11, Palette.muted, .medium)
        subtitle.frame = NSRect(x: 24, y: 33, width: 200, height: 16)
        header.addSubview(subtitle)

        let pin = addButton(header, state.pinned ? "Unpin" : "Pin",
                            frame: NSRect(x: 466, y: 14, width: 56, height: 32),
                            fg: state.pinned ? Palette.ink : Palette.muted,
                            bg: state.pinned ? accent : .clear,
                            size: 11, radius: 10) { [weak self] in
            self?.onPin?()
        }
        pin.layer?.borderWidth = state.pinned ? 0 : 1
        pin.layer?.borderColor = Palette.line.cgColor

        let gear = NSButton(title: "", target: nil, action: nil)
        gear.isBordered = false
        gear.frame = NSRect(x: 530, y: 14, width: 32, height: 32)
        gear.image = NSImage(systemSymbolName: "gearshape", accessibilityDescription: "Settings")
        gear.contentTintColor = state.page == 4 ? accent : Palette.muted
        gear.target = self
        gear.action = #selector(openSettingsPage)
        gear.imageScaling = .scaleProportionallyDown
        header.addSubview(gear)

        let close = NSButton(title: "", target: nil, action: nil)
        close.isBordered = false
        close.frame = NSRect(x: 566, y: 14, width: 32, height: 32)
        close.image = NSImage(systemSymbolName: "chevron.up", accessibilityDescription: "Collapse")
        close.contentTintColor = Palette.white
        close.target = self
        close.action = #selector(closeIsland)
        close.imageScaling = .scaleProportionallyDown
        header.addSubview(close)

        let rule = BgView(radius: 0, fill: Palette.line)
        rule.frame = NSRect(x: 16, y: 58, width: 604, height: 1)
        header.addSubview(rule)
    }

    @objc private func openSettingsPage() {
        show(4)
    }

    @objc private func closeIsland() {
        onClose?()
    }

    // MARK: - Footer

    func buildFooter() {
        footer.subviews.forEach { $0.removeFromSuperview() }

        let rule = BgView(radius: 0, fill: Palette.line)
        rule.frame = NSRect(x: 16, y: 0, width: 604, height: 1)
        footer.addSubview(rule)

        let names = ["Home", "Focus", "Tasks", "Calc", "Settings"]
        let symbols = ["house", "timer", "checklist", "function", "slider.horizontal.3"]
        let start: CGFloat = 122
        for (index, name) in names.enumerated() {
            let active = index == state.page
            let color = active ? accent : Palette.muted
            let button = ClosureButton.make(name) { [weak self] in
                self?.show(index)
            }
            button.frame = NSRect(x: start + CGFloat(index) * 80, y: 6, width: 72, height: 50)
            button.image = NSImage(systemSymbolName: symbols[index], accessibilityDescription: name)
            button.imagePosition = .imageAbove
            button.imageScaling = .scaleProportionallyDown
            button.contentTintColor = color
            button.attributedTitle = styled(name, size: 10, weight: .semibold, color: color)
            footer.addSubview(button)
        }
    }

    // MARK: - Pages

    func show(_ index: Int) {
        state.page = index
        refreshPage = nil
        host.subviews.forEach { $0.removeFromSuperview() }
        switch index {
        case 0: buildHome()
        case 1: buildFocus()
        case 2: buildTasks()
        case 3: buildCalculator()
        default: buildSettings()
        }
        buildHeader()
        buildFooter()
        refreshDynamic()
    }

    private func buildHome() {
        let ring = RingView()
        ring.frame = NSRect(x: 0, y: 2, width: 264, height: 246)
        ring.accent = accent
        host.addSubview(ring)

        let seconds = monoLabel("", 12, accent, .semibold)
        seconds.frame = NSRect(x: 42, y: 72, width: 180, height: 16)
        seconds.alignment = .center
        host.addSubview(seconds)

        let time = monoLabel("", 46, Palette.white, .medium)
        time.frame = NSRect(x: 42, y: 88, width: 180, height: 56)
        time.alignment = .center
        host.addSubview(time)

        let date = label("", 11, Palette.muted, .semibold)
        date.frame = NSRect(x: 42, y: 150, width: 180, height: 16)
        date.alignment = .center
        host.addSubview(date)

        let divider = BgView(radius: 0, fill: Palette.line)
        divider.frame = NSRect(x: 274, y: 16, width: 1, height: 216)
        host.addSubview(divider)

        let card = BgView(radius: 14, fill: Palette.card)
        card.frame = NSRect(x: 294, y: 4, width: 297, height: 92)
        host.addSubview(card)

        let timerTitle = label("", 12, Palette.muted, .semibold)
        timerTitle.frame = NSRect(x: 16, y: 12, width: 180, height: 16)
        card.addSubview(timerTitle)

        let timerTime = monoLabel("", 24, Palette.white, .semibold)
        timerTime.frame = NSRect(x: 16, y: 32, width: 180, height: 30)
        card.addSubview(timerTime)

        let bar = BarView()
        bar.accent = accent
        bar.frame = NSRect(x: 16, y: 72, width: 186, height: 4)
        card.addSubview(bar)

        let start = addButton(card, "Start", frame: NSRect(x: 214, y: 26, width: 68, height: 34),
                              fg: Palette.ink, bg: accent, size: 12, radius: 10) { [weak self] in
            self?.state.timer.toggle()
            self?.refreshDynamic()
        }

        let taskTitle = label("NEXT TASK", 10, Palette.muted, .bold)
        taskTitle.frame = NSRect(x: 294, y: 108, width: 200, height: 14)
        host.addSubview(taskTitle)

        let task = label("Add a task", 14, Palette.white, .semibold)
        task.frame = NSRect(x: 294, y: 126, width: 297, height: 20)
        host.addSubview(task)

        let mediaTitle = label("NOW PLAYING", 10, Palette.muted, .bold)
        mediaTitle.frame = NSRect(x: 294, y: 160, width: 200, height: 14)
        host.addSubview(mediaTitle)

        let song = label("No media playing", 14, Palette.white, .semibold)
        song.frame = NSRect(x: 294, y: 178, width: 226, height: 20)
        host.addSubview(song)

        let artist = label("", 11, Palette.muted, .regular)
        artist.frame = NSRect(x: 294, y: 198, width: 226, height: 16)
        host.addSubview(artist)

        let play = addButton(host, "Play", frame: NSRect(x: 532, y: 176, width: 59, height: 30),
                             fg: Palette.white, bg: Palette.card, size: 11, radius: 9) {
            MediaKey.playPause()
        }

        refreshPage = { [weak self] in
            guard let self else { return }
            let now = Date()
            let formatter = DateFormatter()
            formatter.dateFormat = self.state.settings.clock24 ? "HH:mm" : "h:mm"
            time.stringValue = formatter.string(from: now)
            formatter.dateFormat = self.state.settings.clock24 ? "ss" : "a"
            seconds.stringValue = formatter.string(from: now)
            formatter.dateFormat = "EEE dd MMM"
            date.stringValue = formatter.string(from: now).uppercased()
            ring.seconds = Double(Calendar.current.component(.second, from: now))

            let timer = self.state.timer
            timerTitle.stringValue = timer.mode == .stopwatch ? "Stopwatch" : "\(timer.mode.title) · \(timer.minutes) min"
            timerTime.stringValue = timer.time
            bar.fraction = timer.progress
            setTitle(start, timer.running ? "Pause" : "Start", size: 12, weight: .semibold, color: Palette.ink)

            task.stringValue = self.state.tasks.next?.title ?? "Add a task"
            let media = self.state.media
            song.stringValue = media.title.isEmpty ? "No media playing" : media.title
            artist.stringValue = media.artist
            setTitle(play, media.playing ? "Pause" : "Play", size: 11, weight: .semibold, color: Palette.white)
        }
    }

    private func buildFocus() {
        let ring = RingView()
        ring.frame = NSRect(x: 40, y: 28, width: 190, height: 190)
        ring.accent = accent
        ring.showsProgress = true
        host.addSubview(ring)

        let time = monoLabel("", 32, Palette.white, .semibold)
        time.frame = NSRect(x: 40, y: 104, width: 190, height: 40)
        time.alignment = .center
        host.addSubview(time)

        let status = label("", 11, Palette.muted, .semibold)
        status.frame = NSRect(x: 40, y: 146, width: 190, height: 16)
        status.alignment = .center
        host.addSubview(status)

        var modeButtons: [ClosureButton] = []
        for (index, mode) in FocusTimer.Mode.allCases.enumerated() {
            let active = state.timer.mode == mode
            let button = addButton(host, mode.title,
                                   frame: NSRect(x: 264 + CGFloat(index) * 100, y: 24, width: 94, height: 32),
                                   fg: active ? Palette.ink : Palette.muted,
                                   bg: active ? accent : Palette.card,
                                   size: 12, radius: 10) { [weak self] in
                guard let self else { return }
                if self.state.timer.active && !self.state.timer.finished { return }
                self.state.timer.change(mode, minutes: mode == .focus ? self.state.settings.minutes : 5)
                self.show(1)
            }
            modeButtons.append(button)
        }

        let minusFive = addButton(host, "−5", frame: NSRect(x: 264, y: 84, width: 42, height: 34),
                                  fg: Palette.white, bg: Palette.card, size: 12, radius: 9) { [weak self] in
            self?.adjustTimer(-5)
        }
        let minusOne = addButton(host, "−", frame: NSRect(x: 312, y: 84, width: 32, height: 34),
                                 fg: Palette.white, bg: Palette.card, size: 14, radius: 9) { [weak self] in
            self?.adjustTimer(-1)
        }
        let amount = monoLabel("", 14, Palette.white, .semibold)
        amount.frame = NSRect(x: 348, y: 92, width: 82, height: 20)
        amount.alignment = .center
        host.addSubview(amount)

        let plusOne = addButton(host, "+", frame: NSRect(x: 434, y: 84, width: 32, height: 34),
                                fg: Palette.white, bg: Palette.card, size: 14, radius: 9) { [weak self] in
            self?.adjustTimer(1)
        }
        let plusFive = addButton(host, "+5", frame: NSRect(x: 470, y: 84, width: 42, height: 34),
                                 fg: Palette.white, bg: Palette.card, size: 12, radius: 9) { [weak self] in
            self?.adjustTimer(5)
        }

        let start = addButton(host, "Start", frame: NSRect(x: 264, y: 136, width: 184, height: 44),
                              fg: Palette.ink, bg: accent, size: 14, radius: 12) { [weak self] in
            self?.state.timer.toggle()
            self?.refreshDynamic()
        }

        let reset = addButton(host, "Reset", frame: NSRect(x: 456, y: 136, width: 56, height: 44),
                              fg: Palette.white, bg: Palette.card, size: 11, radius: 12) { [weak self] in
            self?.state.timer.reset()
            self?.refreshDynamic()
        }

        let count = label("", 11, Palette.muted, .regular)
        count.frame = NSRect(x: 264, y: 196, width: 330, height: 16)
        host.addSubview(count)

        refreshPage = { [weak self] in
            guard let self else { return }
            let timer = self.state.timer
            time.stringValue = timer.time
            time.font = NSFont.monospacedDigitSystemFont(ofSize: timer.time.count > 5 ? 26 : 32, weight: .semibold)
            status.stringValue = timer.status
            amount.stringValue = "\(timer.minutes) min"
            count.stringValue = "Focus sessions this run  ·  \(timer.completed)"
            ring.fraction = 1 - timer.progress
            setTitle(start, timer.running ? "Pause" : timer.finished ? "Restart" : "Start",
                     size: 14, weight: .semibold, color: Palette.ink)
            _ = modeButtons
            _ = minusFive
            _ = minusOne
            _ = plusOne
            _ = plusFive
            _ = reset
            ring.setNeedsDisplay(ring.bounds)
        }
    }

    private func adjustTimer(_ amount: Int) {
        let timer = state.timer
        if timer.active && !timer.finished { return }
        let next = max(1, min(120, timer.minutes + amount))
        timer.change(timer.mode, minutes: next)
        if timer.mode == .focus {
            state.settings.minutes = next
            state.settings.save()
        }
        show(1)
    }

    private func buildTasks() {
        let field = NSTextField()
        field.frame = NSRect(x: 0, y: 2, width: 388, height: 34)
        field.placeholderString = "Add a task and press Return"
        field.font = NSFont.systemFont(ofSize: 13)
        field.isBordered = false
        field.drawsBackground = true
        field.backgroundColor = Palette.card
        field.textColor = Palette.white
        field.focusRingType = .none
        field.wantsLayer = true
        field.layer?.cornerRadius = 10
        field.target = self
        field.action = #selector(submitTask)
        host.addSubview(field)
        taskField = field

        addButton(host, "Add", frame: NSRect(x: 396, y: 2, width: 88, height: 34),
                  fg: Palette.ink, bg: accent, size: 12, radius: 10) { [weak self] in
            self?.submitTask()
        }

        addButton(host, "Clear done", frame: NSRect(x: 492, y: 2, width: 112, height: 34),
                  fg: Palette.muted, bg: Palette.card, size: 11, radius: 10) { [weak self] in
            guard let self else { return }
            let finished = self.state.tasks.items.filter { $0.done }
            finished.forEach { self.state.tasks.remove($0.id) }
            self.show(2)
        }

        let scroll = NSScrollView(frame: NSRect(x: 0, y: 46, width: 604, height: 196))
        scroll.drawsBackground = false
        scroll.hasVerticalScroller = true
        scroll.autohidesScrollers = true
        scroll.borderType = .noBorder

        let list = FlippedView(frame: NSRect(x: 0, y: 0, width: 604, height: 0))
        list.wantsLayer = true

        let rows = state.tasks.items
        let height = max(1, CGFloat(rows.count) * 40)
        list.frame = NSRect(x: 0, y: 0, width: 604, height: height)

        if rows.isEmpty {
            let empty = label("No tasks yet. Type one above and press Return.", 13, Palette.dim, .regular)
            empty.frame = NSRect(x: 4, y: 8, width: 560, height: 20)
            list.addSubview(empty)
        } else {
            for (index, item) in rows.enumerated() {
                let row = NSView(frame: NSRect(x: 0, y: CGFloat(index) * 40, width: 604, height: 38))
                list.addSubview(row)

                let dot = addButton(row, item.done ? "Done" : "Open",
                                    frame: NSRect(x: 0, y: 9, width: 48, height: 22),
                                    fg: item.done ? Palette.ink : Palette.muted,
                                    bg: item.done ? accent : Palette.card,
                                    size: 10, radius: 11) { [weak self] in
                    self?.state.tasks.toggle(item.id)
                    self?.show(2)
                }
                dot.layer?.borderWidth = item.done ? 0 : 1
                dot.layer?.borderColor = Palette.line.cgColor

                let title = label(item.title, 13, item.done ? Palette.dim : Palette.white, item.done ? .regular : .semibold)
                title.frame = NSRect(x: 58, y: 11, width: 460, height: 18)
                row.addSubview(title)

                let formatter = DateFormatter()
                formatter.dateFormat = "dd MMM"
                let when = label(formatter.string(from: item.day), 11, Palette.dim, .regular)
                when.frame = NSRect(x: 522, y: 12, width: 50, height: 16)
                row.addSubview(when)

                let remove = addButton(row, "×", frame: NSRect(x: 576, y: 8, width: 24, height: 24),
                                       fg: Palette.muted, bg: .clear, size: 15, radius: 8) { [weak self] in
                    self?.state.tasks.remove(item.id)
                    self?.show(2)
                }
                _ = remove
            }
        }

        scroll.documentView = list
        host.addSubview(scroll)
    }

    func checkForUpdates() {
        updateStatus?.stringValue = "Checking for updates…"
        Updater.shared.check(silent: false) { [weak self] message in
            self?.updateStatus?.stringValue = message
        }
    }

    @objc private func submitTask() {
        guard let field = taskField else { return }
        guard state.tasks.add(field.stringValue) != nil else { return }
        field.stringValue = ""
        show(2)
        if let refreshed = taskField {
            panelBecomesKey()
            window?.makeFirstResponder(refreshed)
        }
    }

    private func panelBecomesKey() {
        window?.makeKey()
    }

    private func buildCalculator() {
        let display = monoLabel(expression.isEmpty ? "0" : expression, 26, Palette.white, .regular)
        display.frame = NSRect(x: 0, y: 0, width: 604, height: 44)
        display.alignment = .right
        display.cell?.lineBreakMode = .byTruncatingHead
        host.addSubview(display)
        displayField = display

        let keys = [
            ["C", "(", ")", "÷"],
            ["7", "8", "9", "×"],
            ["4", "5", "6", "−"],
            ["1", "2", "3", "+"],
            ["0", ".", "%", "="]
        ]
        let width: CGFloat = 146
        let height: CGFloat = 32

        for (row, line) in keys.enumerated() {
            for (column, key) in line.enumerated() {
                let frame = NSRect(x: CGFloat(column) * (width + 6),
                                   y: 56 + CGFloat(row) * (height + 6),
                                   width: width, height: height)
                let isEquals = key == "="
                let button = addButton(host, key, frame: frame,
                                       fg: isEquals ? Palette.ink : Palette.white,
                                       bg: isEquals ? accent : Palette.card,
                                       size: 14, radius: 9) { [weak self] in
                    self?.pressKey(key)
                }
                _ = button
            }
        }
    }

    private func pressKey(_ key: String) {
        switch key {
        case "C":
            expression = ""
        case "=":
            if let value = Calc.evaluate(expression) {
                expression = Calc.format(value)
            } else {
                expression = ""
            }
        default:
            if expression.count < 42 {
                expression += key
            }
        }
        displayField?.stringValue = expression.isEmpty ? "0" : expression
        if let value = Calc.evaluate(expression) {
            displayField?.textColor = Palette.white
            _ = value
        }
    }

    private func buildSettings() {
        let accentTitle = label("ACCENT", 10, Palette.muted, .bold)
        accentTitle.frame = NSRect(x: 0, y: 4, width: 200, height: 14)
        host.addSubview(accentTitle)

        for index in 0...3 {
            let color = Palette.accents[index]
            let active = state.settings.accent == index
            let swatch = addButton(host, "", frame: NSRect(x: CGFloat(index) * 46, y: 24, width: 36, height: 36),
                                   fg: Palette.ink, bg: color, size: 12, radius: 18) { [weak self] in
                guard let self else { return }
                self.state.settings.accent = index
                self.state.settings.save()
                self.eyes.accent = self.accent
                self.onAccent?(index)
                self.show(4)
            }
            swatch.layer?.borderWidth = active ? 2 : 0
            swatch.layer?.borderColor = Palette.white.cgColor
        }

        let clockTitle = label("DROPDOWN DELAY", 10, Palette.muted, .bold)
        clockTitle.frame = NSRect(x: 0, y: 78, width: 200, height: 14)
        host.addSubview(clockTitle)

        let waits: [Double] = [0.1, 0.3, 0.6, 1.0]
        for (index, value) in waits.enumerated() {
            let active = abs(state.settings.hoverDelay - value) < 0.03
            let caption = String(format: "%.1fs", value)
            addButton(host, caption, frame: NSRect(x: CGFloat(index) * 70, y: 98, width: 62, height: 30),
                      fg: active ? Palette.ink : Palette.white,
                      bg: active ? accent : Palette.card,
                      size: 11, radius: 9) { [weak self] in
                guard let self else { return }
                self.state.settings.hoverDelay = value
                self.state.settings.save()
                self.show(4)
            }
        }

        let clockTitle2 = label("CLOCK", 10, Palette.muted, .bold)
        clockTitle2.frame = NSRect(x: 300, y: 78, width: 200, height: 14)
        host.addSubview(clockTitle2)

        addButton(host, state.settings.clock24 ? "24-hour clock: on" : "24-hour clock: off",
                  frame: NSRect(x: 300, y: 98, width: 144, height: 30),
                  fg: Palette.white, bg: Palette.card, size: 12, radius: 10) { [weak self] in
            guard let self else { return }
            self.state.settings.clock24.toggle()
            self.state.settings.save()
            self.show(4)
        }

        addButton(host, state.pinned ? "Pinned open" : "Auto-collapse",
                  frame: NSRect(x: 450, y: 98, width: 150, height: 30),
                  fg: Palette.white, bg: Palette.card, size: 12, radius: 10) { [weak self] in
            self?.onPin?()
            self?.show(4)
        }

        let version = label("Orbit \(Updater.version)  ·  macOS 12 or newer  ·  Unsigned build", 11, Palette.dim, .regular)
        version.frame = NSRect(x: 0, y: 136, width: 360, height: 16)
        host.addSubview(version)

        let status = label("", 11, Palette.muted, .regular)
        status.frame = NSRect(x: 186, y: 162, width: 380, height: 18)
        host.addSubview(status)
        updateStatus = status

        addButton(host, "Check for updates", frame: NSRect(x: 0, y: 154, width: 176, height: 32),
                  fg: Palette.white, bg: Palette.card, size: 12, radius: 10) { [weak self] in
            self?.checkForUpdates()
        }

        let shortcuts = label("Ctrl + Alt + Space opens Orbit. Esc collapses it.\nTasks and settings stay in ~/Library/Application Support/Orbit.",
                              11, Palette.muted, .regular)
        shortcuts.frame = NSRect(x: 0, y: 208, width: 450, height: 36)
        shortcuts.maximumNumberOfLines = 2
        shortcuts.cell?.wraps = true
        host.addSubview(shortcuts)

        addButton(host, "Quit Orbit", frame: NSRect(x: 474, y: 204, width: 130, height: 32),
                  fg: Palette.white, bg: Palette.card, size: 12, radius: 10) { [weak self] in
            self?.onQuit?()
        }

        refreshPage = nil
    }
}

private func hotKeyHandler(_ call: EventHandlerCallRef?, _ event: EventRef?, _ userData: UnsafeMutableRawPointer?) -> OSStatus {
    if let userData = userData {
        let controller = Unmanaged<IslandController>.fromOpaque(userData).takeUnretainedValue()
        DispatchQueue.main.async {
            controller.toggle()
        }
    }
    return noErr
}

final class IslandController: NSObject {
    let state = State()
    let panel: IslandPanel
    let view: RootView

    private var hoverTimer: Timer?
    private var clockTimer: Timer?
    private var animationTimer: Timer?
    private var target: CGFloat = 0
    private var hoverSince: Date?
    private var leaveSince: Date?
    private var clickMonitor: Any?
    private var hotKey: EventHotKeyRef?

    private var expanded: Bool { target > 0.5 }

    override init() {
        panel = IslandPanel(contentRect: NSRect(x: 0, y: 0, width: RootView.width, height: RootView.height),
                            styleMask: [.borderless, .nonactivatingPanel],
                            backing: .buffered, defer: false)
        view = RootView(state: state)
        super.init()
    }

    func setUp() {
        panel.contentView = view
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.level = .statusBar
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]
        panel.hidesOnDeactivate = false
        panel.isMovable = false
        panel.becomesKeyOnlyIfNeeded = true
        panel.ignoresMouseEvents = true
        panel.onEscape = { [weak self] in self?.collapse() }

        view.onClose = { [weak self] in self?.collapse() }
        view.onQuit = { NSApp.terminate(nil) }
        view.onPin = { [weak self] in
            guard let self else { return }
            self.state.pinned.toggle()
            self.state.settings.pinned = self.state.pinned
            self.state.settings.save()
            self.view.buildHeader()
        }
        view.onAccent = { [weak self] _ in
            self?.view.needsDisplay = true
        }

        position()
        panel.orderFrontRegardless()
        view.show(0)

        hoverTimer = Timer.scheduledTimer(withTimeInterval: 1.0 / 30, repeats: true) { [weak self] _ in
            self?.poll()
        }
        clockTimer = Timer.scheduledTimer(withTimeInterval: 0.5, repeats: true) { [weak self] _ in
            self?.tick()
        }
        if let timer = hoverTimer {
            RunLoop.main.add(timer, forMode: .common)
        }
        if let timer = clockTimer {
            RunLoop.main.add(timer, forMode: .common)
        }

        clickMonitor = NSEvent.addGlobalMonitorForEvents(matching: [.leftMouseDown]) { [weak self] _ in
            self?.globalClick()
        }
        registerHotKey()
        tick()
    }

    func position() {
        guard let screen = NSScreen.main else { return }
        let visible = screen.visibleFrame
        let frame = NSRect(x: visible.midX - RootView.width / 2,
                           y: visible.maxY - RootView.height,
                           width: RootView.width, height: RootView.height)
        panel.setFrame(frame, display: true)
    }

    func toggle() {
        if expanded {
            collapse()
        } else {
            open()
        }
    }

    func open(page: Int? = nil, pin: Bool = false) {
        if let page = page { view.show(page) }
        if pin && !state.pinned {
            state.pinned = true
            state.settings.pinned = true
            state.settings.save()
            view.buildHeader()
        }
        if expanded { return }
        target = 1
        hoverSince = nil
        leaveSince = nil
        panel.ignoresMouseEvents = false
        panel.orderFrontRegardless()
        runAnimation()
    }

    func collapse() {
        guard expanded else { return }
        target = 0
        leaveSince = nil
        if panel.firstResponder is NSTextView {
            panel.makeFirstResponder(nil)
        }
        runAnimation()
    }

    private func runAnimation() {
        animationTimer?.invalidate()
        let timer = Timer(timeInterval: 1.0 / 60, repeats: true) { [weak self] _ in
            self?.step()
        }
        animationTimer = timer
        RunLoop.main.add(timer, forMode: .common)
    }

    private func step() {
        let gap = target - view.progress
        if abs(gap) < 0.02 {
            view.progress = target
            animationTimer?.invalidate()
            animationTimer = nil
            if target == 0 {
                panel.ignoresMouseEvents = true
            }
        } else {
            view.progress += gap * 0.24
        }
        view.needsLayout = true
        view.layoutSubtreeIfNeeded()
    }

    private func tick() {
        if state.timer.tick() {
            if let sound = NSSound(named: "Glass") {
                sound.play()
            } else {
                NSSound.beep()
            }
        }
        state.media.refresh()
        view.refreshDynamic()
    }

    private func pillRect(for screen: NSScreen) -> NSRect {
        let visible = screen.visibleFrame
        return NSRect(x: visible.midX - RootView.pillW / 2,
                      y: visible.maxY - RootView.pillH - 8,
                      width: RootView.pillW, height: RootView.pillH)
    }

    private func edgeRect(for screen: NSScreen) -> NSRect {
        let visible = screen.visibleFrame
        return NSRect(x: visible.midX - 126, y: visible.maxY - 4, width: 252, height: 4)
    }

    private func screenAt(_ point: NSPoint) -> NSScreen? {
        NSScreen.screens.first { NSMouseInRect(point, $0.frame, false) } ?? NSScreen.main
    }

    private func poll() {
        let mouse = NSEvent.mouseLocation
        guard let screen = screenAt(mouse) else { return }
        updateGaze(mouse)

        if !expanded {
            if pillRect(for: screen).contains(mouse) || edgeRect(for: screen).contains(mouse) {
                if hoverSince == nil { hoverSince = Date() }
                if let since = hoverSince, Date().timeIntervalSince(since) > state.settings.hoverDelay {
                    open()
                }
            } else {
                hoverSince = nil
            }
            return
        }

        hoverSince = nil
        if state.pinned || panel.firstResponder is NSTextView {
            leaveSince = nil
            return
        }
        let inside = panel.frame.contains(mouse) || pillRect(for: screen).contains(mouse)
        if inside {
            leaveSince = nil
        } else if leaveSince == nil {
            leaveSince = Date()
        } else if let since = leaveSince, Date().timeIntervalSince(since) > 0.32 {
            collapse()
        }
    }

    private func updateGaze(_ mouse: NSPoint) {
        let inWindow = panel.convertPoint(fromScreen: mouse)
        let local = view.convert(inWindow, from: nil)
        let dx = (local.x - RootView.width / 2) / 300
        let dy = (local.y - 150) / 220
        view.eyes.gaze = CGPoint(x: max(-1, min(1, dx)), y: max(-1, min(1, dy)))
    }

    private func globalClick() {
        let mouse = NSEvent.mouseLocation
        if expanded {
            if !panel.frame.contains(mouse) {
                collapse()
            }
            return
        }
        guard let screen = screenAt(mouse) else { return }
        if pillRect(for: screen).contains(mouse) {
            view.eyes.poke()
            open()
        }
    }

    private func registerHotKey() {
        var spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let pointer = Unmanaged.passUnretained(self).toOpaque()
        InstallEventHandler(GetApplicationEventTarget(), hotKeyHandler, 1, &spec, pointer, nil)
        let identity = EventHotKeyID(signature: OSType(0x4F524254), id: 1)
        let modifiers = UInt32(controlKey) | UInt32(optionKey)
        RegisterEventHotKey(UInt32(49), modifiers, identity, GetApplicationEventTarget(), 0, &hotKey)
    }

    deinit {
        if let monitor = clickMonitor {
            NSEvent.removeMonitor(monitor)
        }
        hoverTimer?.invalidate()
        clockTimer?.invalidate()
        animationTimer?.invalidate()
        if let hotKey = hotKey {
            UnregisterEventHotKey(hotKey)
        }
    }
}
