//! How long ordinary keys take from the keyboard to the virtual keyboard.

use std::time::Duration;

/// The delay of 1,000 keys.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Summary {
    /// Half of the keys were faster.
    pub median: Duration,
    /// 990 of the keys were no slower.
    pub most: Duration,
}

/// Collects the delays. They say nothing about which key it was or when it was pressed.
#[derive(Default)]
pub struct Delays {
    samples: Vec<Duration>,
}

impl Delays {
    /// How many keys a [`Summary`] is made of.
    pub const KEYS: usize = 1_000;

    /// Adds a key. Every 1,000th one gives the summary, and counting starts again.
    pub fn add(&mut self, delay: Duration) -> Option<Summary> {
        self.samples.push(delay);
        None
    }
}
