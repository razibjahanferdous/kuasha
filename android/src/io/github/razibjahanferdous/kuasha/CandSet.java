package io.github.razibjahanferdous.kuasha;

import java.util.ArrayList;

/** The candidates for the word being typed. */
public final class CandSet {
    public final ArrayList<String> full = new ArrayList<String>();          // what gets typed (with punctuation)
    public final ArrayList<String> cores = new ArrayList<String>();         // the word part only
    public final ArrayList<Boolean> isCompletion = new ArrayList<Boolean>();
    public String core;                                                     // roman word part (null = no dictionary word)
}
