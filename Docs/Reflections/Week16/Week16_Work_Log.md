# Week 16 Work Log: what actually happened

> A factual record to write your reflection from. It is **not** the reflection. Your reflection must be in your own words (module rule), and AI use stays disclosed.
> Honest note: the work was done in a few long sessions with Claude Code (AI assistant), **not spread over six weeks**. It is grouped here by which week's task it belongs to. If asked, say it like that.

## Tasks: AS3 Testing, Optimisation and Evaluation · SA6 Performance Analysis

## What happened
- An FPS and memory overlay is in the game (`PerformanceMonitor.cs`).
- The movement stutter was a real smoothness problem, fixed with Rigidbody interpolation (`cb21d46`).
- **No performance numbers were measured in our sessions.** The AI was told not to invent profiler results. SA6 needs **your own** measurements from your phone.

## Questions for your reflection
- What FPS did you see on your phone with the overlay on? Did it drop anywhere?
- What did you measure before and after a change? (Only write numbers you really recorded.)
- What would you optimise next, and why?
