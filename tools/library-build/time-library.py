#!/usr/bin/env python3
# SPDX-FileCopyrightText: Copyright (c) Rikarin
# SPDX-License-Identifier: Apache-2.0
#
# Times two `raven` executables compiling the shader library: the jobs of build-library.py (the
# same command lines), each run several times, the two compilers taking turns so that a machine
# whose load changes slows both alike. For each it prints the median wall time and the median of
# the peak resident set size (the child's own, by wait4), and the ratio of the two compilers.
# Not a test: wall time on a shared machine is noise around a number, so repeat and say so.
#
#   tools/library-build/time-library.py [--runs N] <raven-a> <raven-b>
#
# What is timed:
#   whole-spirv, whole-glsl   one process: the whole library as one compilation, written with
#                             its effects, reflection and IR (build-library.py's whole jobs)
#   all                       every build-library.py job but whole-essl and whole-metal, one after
#                             another, as a build compiles the library (time summed, RSS the
#                             largest). A job that fails is timed too, if it fails for both
import os
import statistics
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib

build = importlib.import_module("build-library")


def run(raven, arguments):
    """Wall seconds, peak RSS in bytes and exit status of one run."""
    started = time.perf_counter()
    pid = os.fork()
    if pid == 0:
        null = os.open(os.devnull, os.O_WRONLY)
        os.dup2(null, 1)
        os.dup2(null, 2)
        try:
            os.execv(raven, [raven, *arguments])
        finally:
            os._exit(127)
    _, status, usage = os.wait4(pid, 0)
    seconds = time.perf_counter() - started
    rss = usage.ru_maxrss if sys.platform == "darwin" else usage.ru_maxrss * 1024
    if os.WIFSIGNALED(status) or os.WEXITSTATUS(status) == 127:
        how = f"signal {os.WTERMSIG(status)}" if os.WIFSIGNALED(status) else "it could not start"
        sys.exit(f"'{raven} {' '.join(arguments[:2])} …' failed: {how}")
    return seconds, rss, os.WEXITSTATUS(status)


def measure(raven, selection):
    with tempfile.TemporaryDirectory(prefix="raven-time-") as out:
        total, peak, statuses = 0.0, 0, {}
        for name, arguments in build.jobs(out):
            if name in selection(name):
                seconds, rss, statuses[name] = run(raven, arguments)
                total += seconds
                peak = max(peak, rss)
        return total, peak, statuses


def main():
    arguments = sys.argv[1:]
    runs = 5
    if arguments[:1] == ["--runs"]:
        runs = int(arguments[1])
        arguments = arguments[2:]
    if len(arguments) != 2:
        sys.exit("usage: time-library.py [--runs N] <raven-a> <raven-b>")
    a, b = arguments
    groups = {
        "whole-spirv": lambda name: ["whole-spirv"],
        "whole-glsl": lambda name: ["whole-glsl"],
        "all": lambda name: [name] if name not in ("whole-essl", "whole-metal") else [],
    }
    for group, selection in groups.items():
        results = {a: [], b: []}
        # One run of each first, not counted: the file cache warm for both.
        ended = [measure(raven, selection)[2] for raven in (a, b)]
        for name, status in ended[0].items():
            if status != ended[1][name]:
                sys.exit(f"job {name} ends with {status} from {a} and with {ended[1][name]} from {b}: nothing to compare")
        for _ in range(runs):
            for raven in (a, b):
                results[raven].append(measure(raven, selection))
        line = [group]
        medians = {}
        for raven in (a, b):
            seconds = statistics.median(r[0] for r in results[raven])
            rss = statistics.median(r[1] for r in results[raven])
            spread = f"{min(r[0] for r in results[raven]):.2f}-{max(r[0] for r in results[raven]):.2f}"
            medians[raven] = (seconds, rss)
            line.append(f"{raven}: {seconds:.3f} s (range {spread}), {rss / 1048576:.0f} MB")
        ratio = medians[b][0] / medians[a][0]
        memory = medians[b][1] / medians[a][1]
        line.append(f"b/a time {ratio:.2f}x, memory {memory:.2f}x")
        print(" | ".join(line), flush=True)


if __name__ == "__main__":
    main()
