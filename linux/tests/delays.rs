//! The delay of ordinary keys.

use std::time::Duration;

use navpaky_linux::delays::{Delays, Summary};

/// 1 to 1,000 microseconds, the slow ones first.
fn add_thousand(delays: &mut Delays) -> Vec<Option<Summary>> {
    (1..=1_000)
        .rev()
        .map(|micros| delays.add(Duration::from_micros(micros)))
        .collect()
}

#[test]
fn every_thousandth_key_gives_a_summary() {
    let mut delays = Delays::default();
    for _ in 0..2 {
        let summaries = add_thousand(&mut delays);
        let (last, before) = summaries.split_last().expect("no key was added");
        assert!(before.iter().all(Option::is_none));
        let expected = Summary {
            median: Duration::from_micros(500),
            most: Duration::from_micros(990),
        };
        assert_eq!(*last, Some(expected));
    }
}
