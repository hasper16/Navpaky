//! What travels between the helper and the session part.

use std::num::NonZeroU32;

use navpaky_linux::messages::{Answer, Control, Request, RequestKind};

#[test]
fn request_holds_its_number_and_kind_and_nothing_else() {
    let focus = Request {
        number: 7,
        kind: RequestKind::Focus,
    };
    let switch = Request {
        number: 255,
        kind: RequestKind::Switch,
    };
    assert_eq!(focus.to_bytes(), [7, 1]);
    assert_eq!(switch.to_bytes(), [255, 2]);
    assert!(Request::from_bytes([7, 1]) == Some(focus));
    assert!(Request::from_bytes([255, 2]) == Some(switch));
}

#[test]
fn request_of_an_unknown_kind_is_refused() {
    assert!(Request::from_bytes([7, 1]).is_some());
    assert!(Request::from_bytes([7, 0]).is_none());
    assert!(Request::from_bytes([7, 3]).is_none());
}

#[test]
fn answers_are_read_as_they_were_sent() {
    let control = NonZeroU32::new(70_000).map(Control);
    for answer in [
        Answer::Focus { number: 3, control },
        Answer::Focus {
            number: 3,
            control: None,
        },
        Answer::Switch {
            number: 200,
            switched: true,
        },
        Answer::Switch {
            number: 200,
            switched: false,
        },
        Answer::Moved { control },
        Answer::Moved { control: None },
    ] {
        assert!(Answer::from_bytes(answer.to_bytes()) == Some(answer));
    }
}

#[test]
fn senseless_answers_are_refused() {
    assert!(Answer::from_bytes([2, 200, 1, 0, 0, 0]).is_some());
    assert!(Answer::from_bytes([0; 6]).is_none(), "unknown kind");
    assert!(
        Answer::from_bytes([2, 200, 2, 0, 0, 0]).is_none(),
        "neither yes nor no"
    );
}
